using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 피솔라. 자식 컴포넌트들을 묶어 주는 역할만 한다.
/// 이동은 이동 상태(지상/수중)가, 체력과 호흡은 각 컴포넌트가, 추가 동작은 능력이 맡는다.
/// 공격은 공격 컴포넌트가, 주운 보상은 소지품 컴포넌트가, 장신구는 CharmLoadout이 맡는다.
/// 여기서는 어떤 이동 상태를 쓸지 고르고, 사망과 부활 순서를 정한다.
/// </summary>
public partial class Player : CharacterBody2D, IHazardTarget, IWaterContact, IBreather, IRespawnable, IRestable, ICollector, ITraveler, IHudSource, IMotionStatus, IProgressHolder, ICharmHolder, IShopper, IAbilityHolder, ICurrentRider, ICrosser, IChestOpener
{
    [Signal] public delegate void DiedEventHandler();
    [Signal] public delegate void RespawnedEventHandler();

    /// <summary>맞았을 때 튕겨 나가는 속도. X는 피해 원인의 반대쪽으로 적용된다.</summary>
    [Export] public Vector2 Knockback = new(120f, -200f);
    [Export] public float RespawnDelay = 1.3f;
    [Export] public StringName HurtAnimation = "hurt";
    [Export] public float HurtTime = 0.3f;
    [Export] public StringName DeathAnimation = "faint";
    [Export] public StringName OpenLandAnimation = "open_land";
    [Export] public StringName OpenWaterAnimation = "open_water";
    /// <summary>조각을 다 모았을 때 오르는 최대 체력(반 칸 단위)과 호흡(초).</summary>
    [Export] public int HealthPerUpgrade = 2;
    [Export] public float BreathPerUpgrade = 10f;

    public bool IsSwimming => _current == _swim;
    public bool IsGrounded => _crossingOnFoot || IsOnFloor();
    public bool IsHeadUnderwater => _water.IsBelowSurface(Bounds.Position.Y, 2f);
    public bool IsDead { get; private set; }
    public bool IsDown => IsDead || IsCrossing;
    public bool IsCrossing { get; private set; }
    public Vector2 Heading => _input.Direction;

    public IReadOnlyHealth Health => _health;
    public IReadOnlyBreath Breath => _breath;
    public IReadOnlyInventory Inventory => _inventory;

    public IReadOnlyList<Ability> Abilities => _abilities;
    public IReadOnlyList<Charm> Charms => _loadout.Charms;
    public int SlotsFor(CharmKind kind) => _loadout.SlotsFor(kind);

    public StringName ActionAnimation => IsDead ? DeathAnimation : _hurtTimer > 0f ? HurtAnimation : _gesture.IsActive ? _gesture.Animation : _attack.Animation;
    public float ActionTilt => ActionAnimation == _attack.Animation ? _attack.Tilt : 0f;
    public int ActionSerial => _attack.Serial + _gesture.Serial + _reactionSerial;

    public Rect2 Bounds => new(GlobalPosition - _halfExtents, _halfExtents * 2f);

    private WaterSensor _water;
    private HealthComponent _health;
    private BreathComponent _breath;
    private InventoryComponent _inventory;
    private AttackComponent _attack;
    private GestureComponent _gesture;
    private CharmLoadout _loadout;
    private PlayerInput _input;
    private MovementState _land;
    private MovementState _swim;
    private MovementState _current;
    private MovementContext _ctx;
    private readonly List<Ability> _abilities = new();
    /// <summary>땅에서 동작을 하는 동안 바닥에 붙어 있게 하는 속도.</summary>
    private const float FloorPress = 60f;
    /// <summary>상자에서 이만큼 더 떨어져 있어도 다가서지 않고 연다.</summary>
    private const float OpeningSlack = 5f;

    private Vector2 _halfExtents = new(5f, 11f);
    private Vector2 _respawnPosition;
    private float _hurtTimer;
    private int _reactionSerial;
    private bool _crossingOnFoot;

    public override void _Ready()
    {
        AddToGroup(Groups.Player);
        AddToGroup(Groups.ProgressHolders);
        CollisionLayer = PhysicsLayers.Player;
        CollisionMask = PhysicsLayers.World;
        _respawnPosition = GlobalPosition;

        _water = GetNode<WaterSensor>("WaterSensor");
        _health = GetNode<HealthComponent>("Health");
        _breath = GetNode<BreathComponent>("Breath");
        _land = GetNode<MovementState>("Movement/Land");
        _swim = GetNode<MovementState>("Movement/Swim");
        _inventory = GetNode<InventoryComponent>("Inventory");
        _attack = GetNode<AttackComponent>("Attack");
        _gesture = GetNode<GestureComponent>("Gesture");
        _loadout = GetNode<CharmLoadout>("Charms");

        foreach (var child in GetNode("Abilities").GetChildren())
        {
            if (child is Ability ability)
                _abilities.Add(ability);
        }

        if (GetNodeOrNull<CollisionShape2D>("CollisionShape2D")?.Shape is RectangleShape2D rect)
            _halfExtents = rect.Size / 2f;

        _input = new PlayerInput(this);
        _ctx = new MovementContext(this, _water, _input, _abilities);
        _current = _land;
        _current.Enter(_ctx);

        _health.Damaged += OnDamaged;
        _health.Depleted += Die;
        _breath.Depleted += Die;
        _inventory.UpgradeCompleted += OnUpgradeCompleted;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsDead || IsCrossing)
            return;

        float dt = (float)delta;
        SwitchState(_water.IsBelowSurface(GlobalPosition.Y) ? _swim : _land);
        _hurtTimer = Mathf.Max(0f, _hurtTimer - dt);
        if (_gesture.IsActive)
            HoldGesture(dt);
        else if (_hurtTimer > 0f || !AbilityMoves(dt))
        {
            _current.PhysicsUpdate(_ctx, dt);
            if (_hurtTimer <= 0f)
                _attack.Tick(_input, IsSwimming, dt);
        }
        // 해류는 안에 있는 동안 매번 다시 떠민다.
        _ctx.Flow = Vector2.Zero;
        MoveAndSlide();
        _breath.Tick(dt, IsHeadUnderwater);
    }

    /// <summary>상자를 여는 동안에는 조작을 받지 않고 상자 옆에 선다.</summary>
    private void HoldGesture(float delta)
    {
        var step = _gesture.StepFrom(GlobalPosition, delta);
        Velocity = IsSwimming ? step : new Vector2(step.X, FloorPress);
        _gesture.Tick(delta);
    }

    /// <summary>돌진이나 벽타기처럼 이동을 대신 맡은 능력이 있으면 true.</summary>
    private bool AbilityMoves(float delta)
    {
        foreach (var ability in _abilities)
        {
            if (!ability.Unlocked || !ability.TryMove(_ctx, delta))
                continue;
            _attack.Cancel();
            return true;
        }
        return false;
    }

    private void InterruptAbilities()
    {
        foreach (var ability in _abilities)
            ability.Interrupt();
    }

    private void SwitchState(MovementState next)
    {
        if (next == _current)
            return;
        _current.Exit(_ctx);
        _current = next;
        _current.Enter(_ctx);
    }

    // ---------- 인터페이스 구현: 다른 오브젝트가 플레이어에게 거는 말 ----------

    public bool TakeDamage(int amount, Vector2 sourcePosition) => !IsDown && _health.TakeDamage(amount, sourcePosition);

    public void OnWaterEntered(IWaterVolume volume) => _water.Enter(volume);

    public void OnWaterExited(IWaterVolume volume) => _water.Exit(volume);

    public void Push(Vector2 flow) => _ctx.Flow += flow;

    public void AddAirSource() => _breath.AddAirSource();

    public void RemoveAirSource() => _breath.RemoveAirSource();

    public void SetRespawnPoint(Vector2 globalPosition) => _respawnPosition = globalPosition;

    public void Rest()
    {
        _health.Reset();
        _breath.Reset();
    }

    public void TravelTo(Vector2 globalPosition)
    {
        GlobalPosition = globalPosition;
        Velocity = Vector2.Zero;
        ResetPhysicsInterpolation();
    }

    // ---------- 구역 사이를 지나기 ----------

    public void BeginCrossing()
    {
        IsCrossing = true;
        _gesture.Cancel();
        _attack.Cancel();
        InterruptAbilities();
    }

    public void CarryTo(Vector2 globalPosition, Vector2 velocity, bool onFoot)
    {
        GlobalPosition = globalPosition;
        SwitchState(_water.IsBelowSurface(globalPosition.Y) ? _swim : _land);
        Velocity = velocity;
        _crossingOnFoot = onFoot;
    }

    public void EndCrossing(Vector2 velocity)
    {
        Velocity = velocity;
        _crossingOnFoot = false;
        _ctx.Flow = Vector2.Zero;
        IsCrossing = false;
    }

    // ---------- 보상 ----------

    public bool BeginOpening(Vector2 chest, float reach)
    {
        if (IsDown || _hurtTimer > 0f || _gesture.IsActive || !(IsSwimming || IsOnFloor()))
            return false;
        bool onLeft = GlobalPosition.X < chest.X;
        float distance = Mathf.Clamp(Mathf.Abs(GlobalPosition.X - chest.X), reach, reach + OpeningSlack);
        var spot = new Vector2(chest.X + (onLeft ? -distance : distance), chest.Y - _halfExtents.Y);
        // 옮겨 설 자리가 허공이면 지금 자리에서 연다.
        if (!IsSwimming && !TestMove(new Transform2D(0f, spot - new Vector2(0f, 2f)), new Vector2(0f, 8f)))
            spot.X = GlobalPosition.X;
        _attack.Cancel();
        InterruptAbilities();
        _gesture.Play(IsSwimming ? OpenWaterAnimation : OpenLandAnimation, spot, onLeft);
        return true;
    }

    public bool HasAbility(StringName abilityName) => _abilities.Exists(a => a.Name == abilityName && a.Unlocked);


    public void AddShells(int amount) => _inventory.AddShells(amount);

    public bool TrySpendShells(int amount) => _inventory.TrySpendShells(amount);

    public void AddPiece(PieceKind kind) => _inventory.AddPiece(kind);

    public bool FindAbility(StringName abilityName)
    {
        foreach (var ability in _abilities)
        {
            if (ability.Name != abilityName)
                continue;
            ability.Find();
            return true;
        }
        return false;
    }

    public Charm AddCharm(StringName charmName) => _loadout.Acquire(charmName);

    public bool TryEquip(Charm charm) => _loadout.TryEquip(charm);

    public void Unequip(Charm charm) => _loadout.Unequip(charm);

    private void OnUpgradeCompleted(int pieceKind)
    {
        Upgrade((PieceKind)pieceKind, 1);
    }

    private void Upgrade(PieceKind kind, int times)
    {
        if (kind == PieceKind.Health)
            _health.RaiseMax(HealthPerUpgrade * times);
        else
            _breath.MaxBreath += BreathPerUpgrade * times;
    }

    // ---------- 저장과 이어하기 ----------

    public void WriteProgress(SaveData data)
    {
        data.HasPosition = true;
        data.X = _respawnPosition.X;
        data.Y = _respawnPosition.Y;
        data.Shells = _inventory.Shells;
        data.HealthPieces = _inventory.HealthPieces;
        data.BreathPieces = _inventory.BreathPieces;
        data.Abilities.Clear();
        foreach (var ability in _abilities)
        {
            if (ability.Found)
                data.Abilities.Add(ability.Name);
        }
    }

    public void ReadProgress(SaveData data)
    {
        _inventory.Restore(data.Shells, data.HealthPieces, data.BreathPieces);
        Upgrade(PieceKind.Health, data.HealthPieces / _inventory.PiecesPerUpgrade);
        Upgrade(PieceKind.Breath, data.BreathPieces / _inventory.PiecesPerUpgrade);
        foreach (var ability in data.Abilities)
            FindAbility(ability);

        if (data.HasPosition)
        {
            _respawnPosition = new Vector2(data.X, data.Y);
            TravelTo(_respawnPosition);
        }
        Rest();
    }

    // ---------- 피격, 사망, 부활 ----------

    private void OnDamaged(int amount, Vector2 sourcePosition)
    {
        if (_health.IsDepleted)
            return;
        float side = GlobalPosition.X >= sourcePosition.X ? 1f : -1f;
        Velocity = new Vector2(Knockback.X * side, Knockback.Y);
        _gesture.Cancel();
        _attack.Cancel();
        InterruptAbilities();
        _hurtTimer = HurtTime;
        _reactionSerial++;
    }

    public void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        Velocity = Vector2.Zero;
        _gesture.Cancel();
        _attack.Cancel();
        InterruptAbilities();
        _reactionSerial++;
        EmitSignal(SignalName.Died);
        GetTree().CreateTimer(RespawnDelay).Timeout += Respawn;
    }

    private void Respawn()
    {
        TravelTo(_respawnPosition);
        Rest();
        _hurtTimer = 0f;
        foreach (var ability in _abilities)
            ability.OnRespawned();

        SwitchState(_land);
        IsDead = false;
        GetTree().CallGroup(Groups.Resettable, nameof(IResettable.ResetState));
        EmitSignal(SignalName.Respawned);
    }
}
