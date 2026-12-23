using System;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 적의 공통 몸. 이동 상태, 물 감지, 체력은 플레이어와 같은 부품을 쓰고, 판단은 EnemyBrain이 한다.
/// 물속에서는 중력이 사라지지만 호흡은 없고, IHazardTarget이 아니므로 가시에 맞지 않는다.
/// </summary>
public partial class Enemy : CharacterBody2D, IDamageable, IAfflictable, IWaterContact, IResettable, ISleeper
{
    /// <summary>쓰러지면 나오는 보상. 비우면 아무것도 나오지 않는다.</summary>
    [Export] public PackedScene Drop { get; set; }
    /// <summary>기본 체력에 더하는 값. 뒤쪽 구역의 적을 튼튼하게 한다.</summary>
    [Export] public int ExtraHealth;
    [Export] public float HitKnockback = 110f;

    private HealthComponent _health;
    private WaterSensor _water;
    private MovementState _land;
    private MovementState _swim;
    private MovementState _current;
    private MovementContext _ctx;
    private EnemyBrain _brain;
    private IDamageFilter[] _filters = Array.Empty<IDamageFilter>();
    private Vector2 _home;
    private float _stunTimer;
    private bool _dropped;
    private bool _alive = true;
    private bool _asleep;
    private string _dropFlag;

    public override void _Ready()
    {
        AddToGroup(Groups.Resettable);
        CollisionLayer = PhysicsLayers.Enemy;
        CollisionMask = PhysicsLayers.World;

        _health = GetNode<HealthComponent>("Health");
        _health.RaiseMax(ExtraHealth);
        _water = GetNode<WaterSensor>("WaterSensor");
        _land = GetNode<MovementState>("Movement/Land");
        _swim = GetNode<MovementState>("Movement/Swim");
        _brain = GetNode<EnemyBrain>("Brain");
        _filters = GetChildren().OfType<IDamageFilter>().ToArray();
        _home = GlobalPosition;
        _dropFlag = GameSession.FlagFor(this);
        _dropped = GameSession.HasFlag(_dropFlag);
        _brain.Setup(this);
        _ctx = new MovementContext(this, _water, _brain, Array.Empty<Ability>());
        _current = _land;
        _health.Damaged += OnDamaged;
        _health.Depleted += OnDepleted;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        var next = _water.IsBelowSurface(GlobalPosition.Y) ? _swim : _land;
        if (next != _current)
        {
            _current.Exit(_ctx);
            _current = next;
            _current.Enter(_ctx);
        }

        if (_stunTimer > 0f)
        {
            _stunTimer -= dt;
        }
        else
        {
            _brain.Tick(this, dt);
            if (_brain.Burst is { } burst)
                Velocity = burst;
            else
                _current.PhysicsUpdate(_ctx, dt);
        }
        MoveAndSlide();
    }

    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        foreach (var filter in _filters)
            amount = filter.Filter(amount, sourcePosition);
        return _health.TakeDamage(amount, sourcePosition);
    }

    public bool IsDefeated => _health.IsDepleted;

    public bool Afflict(int amount, Vector2 sourcePosition) => !_asleep && _health.TakeDamage(amount, sourcePosition);

    public void OnWaterEntered(IWaterVolume volume) => _water.Enter(volume);

    public void OnWaterExited(IWaterVolume volume) => _water.Exit(volume);

    public void ResetState()
    {
        GlobalPosition = _home;
        ResetPhysicsInterpolation();
        Velocity = Vector2.Zero;
        _stunTimer = 0f;
        _health.Reset();
        _brain.Restart();
        SetAlive(true);
    }

    private void OnDamaged(int amount, Vector2 sourcePosition)
    {
        float side = GlobalPosition.X >= sourcePosition.X ? 1f : -1f;
        Velocity = new Vector2(HitKnockback * side, 0f);
        _stunTimer = 0.15f;
    }

    private void OnDepleted()
    {
        SetAlive(false);
        // 부활로 되살아난 적을 다시 잡아도 보상은 한 번만 나온다.
        if (Drop == null || _dropped)
            return;
        _dropped = true;
        GameSession.Raise(_dropFlag);
        var drop = Drop.Instantiate<Node2D>();
        drop.Position = Position;
        GetParent().CallDeferred(Node.MethodName.AddChild, drop);
    }

    public void SetAsleep(bool asleep)
    {
        if (_asleep == asleep)
            return;
        _asleep = asleep;
        UpdateActivity();
    }

    private void SetAlive(bool alive)
    {
        _alive = alive;
        Visible = alive;
        UpdateActivity();
    }

    private void UpdateActivity()
        => SetDeferred(Node.PropertyName.ProcessMode, (int)(_alive && !_asleep ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled));
}
