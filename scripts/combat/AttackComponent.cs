using System;
using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 공격 순서만 맡는다: 누르면 일반 공격, 누르고 있으면 기를 모으고, 다 모은 뒤 떼면 강공격.
/// 지상과 수중에서 쓰는 공격은 AttackProfile로 받는다. 방향은 공격이 시작될 때 한 번 정하고 끝날 때까지 바꾸지 않는다. 맞는 쪽은 IDamageable로만 안다.
/// </summary>
public partial class AttackComponent : Node
{
    /// <summary>공격이 실제로 피해를 줬을 때마다 보낸다.</summary>
    [Signal] public delegate void StruckEventHandler();
    /// <summary>공격이 맞을 때마다 보낸다. 막혔으면 hurt가 false다.</summary>
    [Signal] public delegate void LandedEventHandler(int damage, bool hurt);

    /// <summary>무엇을 어떻게 때렸는지까지 알아야 하는 장신구가 듣는다.</summary>
    public event Action<AttackHit> Hit;
    /// <summary>휘두르는 순간 불린다. 방향과 강공격인지를 넘긴다.</summary>
    public event Action<Vector2, bool> Swung;

    private enum Phase { Ready, Attacking, Charging }

    [Export] public CharacterBody2D Body { get; set; }
    [Export] public SpriteFacing Facing { get; set; }
    [Export] public SpriteFrames EffectFrames { get; set; }

    [ExportGroup("공격 종류")]
    [Export] public AttackProfile LandAttack { get; set; }
    [Export] public AttackProfile LandHeavy { get; set; }
    [Export] public AttackProfile WaterAttack { get; set; }
    [Export] public AttackProfile WaterHeavy { get; set; }

    [ExportGroup("차징")]
    /// <summary>강공격이 준비될 때까지 누르고 있어야 하는 시간(초).</summary>
    [Export] public float ChargeTime = 0.7f;
    [Export] public StringName LandChargeAnimation = "charge_land";
    [Export] public StringName WaterChargeAnimation = "charge_water";
    [Export] public float ChargeEffectScale = 0.25f;
    /// <summary>기를 모으는 동안 마우스가 옆으로 이보다 멀리 있어야 그쪽으로 돌아본다.</summary>
    [Export] public float ChargeTurnDistance = 6f;

    /// <summary>모든 공격, 강공격, 수중 공격에 더하는 피해량.</summary>
    public int BonusDamage { get; set; }
    public int BonusHeavyDamage { get; set; }
    public int BonusWaterDamage { get; set; }
    /// <summary>지상 공격, 수중 공격, 강공격의 피해를 올리는 비율과 기를 빨리 모으는 비율. 0.06이면 6%.</summary>
    public float LandRate { get; set; }
    public float WaterRate { get; set; }
    public float HeavyRate { get; set; }
    public float ChargeRate { get; set; }
    /// <summary>지금 보여 줄 동작. 공격 중이 아니면 빈 이름.</summary>
    public StringName Animation { get; private set; } = "";
    /// <summary>동작을 새로 시작할 때마다 1씩 늘어난다.</summary>
    public int Serial { get; private set; }
    /// <summary>공격 방향에 맞춰 몸 그림을 기울일 각도.</summary>
    public float Tilt { get; private set; }
    public bool IsCharged => _phase == Phase.Charging && _time >= ChargeTime / (1f + ChargeRate);

    private Phase _phase;
    private DamageRoll _roll;
    private AttackProfile _profile;
    private float _time;
    private bool _struck;
    private AnimatedSprite2D _chargeEffect;
    private readonly HashSet<ulong> _alreadyHit = new();
    private readonly RectangleShape2D _shape = new();

    private Vector2 _aim = Vector2.Right;
    private bool _holdingFacing;

    private float Side => Facing == null || Facing.FacingRight ? 1f : -1f;
    /// <summary>보는 쪽(왼쪽 또는 오른쪽)에서 공격 방향까지 돌린 각도.</summary>
    private float Turn => new Vector2(Side, 0f).AngleTo(_aim);

    /// <summary>주인이 매 물리 프레임 부른다.</summary>
    public void Tick(IAttackInput input, bool swimming, float delta)
    {
        _time += delta;

        if (_phase == Phase.Attacking)
            UpdateAttack();
        else if (_phase == Phase.Charging)
            UpdateCharge(input, swimming);

        if (_phase != Phase.Ready)
            return;
        if (input.AttackPressed)
            StartAttack(swimming ? WaterAttack : LandAttack, input);
        else if (input.AttackHeld && _profile != null)
            StartCharge(swimming);
        else if (!input.AttackHeld)
            _profile = null;
    }

    /// <summary>맞거나 쓰러졌을 때 하던 공격을 그만둔다.</summary>
    public void Cancel()
    {
        Finish();
        _profile = null;
    }

    private void StartAttack(AttackProfile profile, IAttackInput input)
    {
        if (profile == null)
            return;
        _phase = Phase.Attacking;
        _profile = profile;
        _time = 0f;
        _struck = false;
        _alreadyHit.Clear();
        TakeAim(profile, input);
        bool upward = _aim == Vector2.Up && !profile.UpAnimation.IsEmpty;
        Show(upward ? profile.UpAnimation : profile.Animation, upward ? 0f : Turn);
    }

    private void TakeAim(AttackProfile profile, IAttackInput input)
    {
        var facing = new Vector2(Side, 0f);
        _aim = profile.Aim?.Direct(input.AimFrom(Body.GlobalPosition), facing) ?? facing;
        FaceTowards(_aim.X);
    }

    /// <summary>공격하거나 기를 모으는 동안 겨눈 쪽을 보게 붙잡는다. 곧장 위아래면 보던 쪽을 그대로 본다.</summary>
    private void FaceTowards(float x)
    {
        if (Facing == null)
            return;
        Facing.Hold(Mathf.Abs(x) < 0.01f ? Facing.FacingRight : x > 0f);
        _holdingFacing = true;
    }

    private void Lunge()
    {
        var velocity = _aim * _profile.Lunge;
        // 곧장 옆으로 나갈 때는 떨어지거나 떠오르던 속도를 그대로 둔다.
        velocity.Y = Mathf.IsZeroApprox(_aim.Y) ? Body.Velocity.Y : Mathf.Max(velocity.Y, -_profile.MaxRise);
        Body.Velocity = velocity;
    }

    private void UpdateAttack()
    {
        if (_time >= _profile.Windup && !_struck)
        {
            _struck = true;
            if (_profile.Lunge > 0f)
                Lunge();
            SpawnEffect(_profile);
            Swung?.Invoke(_aim, IsHeavy);
        }

        if (_struck && _time < _profile.Windup + _profile.Active)
            HitTargets();

        if (_time >= _profile.Duration)
            Finish();
    }

    private void HitTargets()
    {
        _shape.Size = _profile.HitSize;
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = _shape,
            Transform = new Transform2D(Turn, Body.GlobalPosition + HitOffset(_profile)),
            CollisionMask = PhysicsLayers.Enemy,
        };
        foreach (var hit in Body.GetWorld2D().DirectSpaceState.IntersectShape(query))
        {
            var node = hit["collider"].AsGodotObject();
            if (node is not IDamageable target || !_alreadyHit.Add(node.GetInstanceId()))
                continue;
            int damage = NextDamage();
            bool hurt = target.TakeDamage(damage, Body.GlobalPosition);
            EmitSignal(SignalName.Landed, _profile.Damage, hurt);
            Hit?.Invoke(new AttackHit(node as Node2D, damage, hurt, IsHeavy));
            if (hurt)
                EmitSignal(SignalName.Struck);
        }
    }

    private bool IsHeavy => _profile == LandHeavy || _profile == WaterHeavy;
    private bool IsWater => _profile == WaterAttack || _profile == WaterHeavy;

    private int NextDamage()
    {
        int damage = _profile.Damage + BonusDamage + (IsHeavy ? BonusHeavyDamage : 0) + (IsWater ? BonusWaterDamage : 0);
        return _roll.Next(damage, (IsWater ? WaterRate : LandRate) + (IsHeavy ? HeavyRate : 0f));
    }

    private void StartCharge(bool swimming)
    {
        _phase = Phase.Charging;
        _time = 0f;
        Show(swimming ? WaterChargeAnimation : LandChargeAnimation);
        _chargeEffect = CreateEffect("charge", ChargeEffectScale);
        if (_chargeEffect != null)
            Body.AddChild(_chargeEffect);
    }

    private void UpdateCharge(IAttackInput input, bool swimming)
    {
        var target = input.AimFrom(Body.GlobalPosition);
        if (Mathf.Abs(target.X) > ChargeTurnDistance)
            FaceTowards(target.X);
        var animation = swimming ? WaterChargeAnimation : LandChargeAnimation;
        if (Animation != animation)
            Show(animation);
        if (_chargeEffect != null)
        {
            _chargeEffect.Animation = IsCharged ? "charged" : "charge";
            _chargeEffect.Rotation += (IsCharged ? 9f : 4f) * (float)Body.GetPhysicsProcessDeltaTime();
        }

        if (input.AttackHeld)
            return;

        bool charged = IsCharged;
        Finish();
        _profile = null;
        if (charged)
            StartAttack(swimming ? WaterHeavy : LandHeavy, input);
    }

    private void Finish()
    {
        _phase = Phase.Ready;
        _time = 0f;
        Animation = "";
        Tilt = 0f;
        if (_holdingFacing)
            Facing.Release();
        _holdingFacing = false;
        _chargeEffect?.QueueFree();
        _chargeEffect = null;
    }

    private void Show(StringName animation, float tilt = 0f)
    {
        Tilt = tilt;
        Animation = animation;
        Serial++;
    }

    private Vector2 HitOffset(AttackProfile profile) =>
        new Vector2(profile.HitOffset.X * Side, profile.HitOffset.Y).Rotated(Turn);

    private void SpawnEffect(AttackProfile profile)
    {
        var effect = CreateEffect(profile.EffectAnimation, profile.EffectScale);
        if (effect == null)
            return;
        effect.Position = HitOffset(profile);
        effect.Rotation = Turn;
        effect.FlipH = Side < 0f;
        Body.AddChild(effect);
        effect.Play();
        var fade = effect.CreateTween();
        fade.TweenInterval(profile.Active);
        fade.TweenProperty(effect, "modulate:a", 0f, 0.12f);
        fade.TweenCallback(Callable.From(effect.QueueFree));
    }

    private AnimatedSprite2D CreateEffect(StringName animation, float scale)
    {
        if (EffectFrames == null || !EffectFrames.HasAnimation(animation))
            return null;
        return new AnimatedSprite2D
        {
            SpriteFrames = EffectFrames,
            Animation = animation,
            Scale = Vector2.One * scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
            ZIndex = 1,
        };
    }
}
