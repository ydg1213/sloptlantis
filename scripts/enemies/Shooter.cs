using Godot;

namespace Fisola;

/// <summary>플레이어가 보이면 신호를 준 뒤 탄을 쏘는 부품. 어떤 적에게든 붙일 수 있다.</summary>
public partial class Shooter : Node, IThreat, IAttacker
{
    [Export] public CharacterBody2D Body { get; set; }
    [Export] public float SightRadius = 170f;
    [Export] public bool OnlyInWater;
    [Export] public float Interval = 2.2f;
    [Export] public float WarnTime = 0.45f;
    /// <summary>한 번에 쏘는 탄의 수와 벌어지는 각도(도).</summary>
    [Export] public int Count = 1;
    [Export] public float SpreadDegrees = 20f;
    [Export] public float ShotSpeed = 120f;
    /// <summary>0보다 크면 탄이 포물선으로 떨어진다.</summary>
    [Export] public float ShotGravity;
    [Export] public float ShotRadius = 4f;
    [Export] public int Damage = 1;
    [Export] public Color ShotColor = new(0.5f, 0.3f, 0.7f);

    /// <summary>쏜 뒤 공격 동작을 보여 주는 시간.</summary>
    [Export] public float FollowThrough = 0.35f;

    private float _timer;
    private float _followThrough;

    public bool IsThreatening { get; private set; }
    public bool IsAttacking => _followThrough > 0f;

    public override void _Ready() => _timer = Interval * 0.5f;

    public override void _PhysicsProcess(double delta)
    {
        _timer -= (float)delta;
        _followThrough -= (float)delta;
        if (_timer > WarnTime)
            return;
        var target = EnemySight.Find(Body, SightRadius, OnlyInWater);
        if (!IsThreatening)
        {
            // 보이는 동안에만 신호를 시작한다.
            if (target != null)
            {
                IsThreatening = true;
                _timer = WarnTime;
            }
            return;
        }
        if (_timer > 0f)
            return;

        IsThreatening = false;
        _timer = Interval;
        if (target is { } at)
            Fire(at);
    }

    private void Fire(Vector2 target)
    {
        _followThrough = FollowThrough;
        var aim = AimAt(target - Body.GlobalPosition);
        for (int i = 0; i < Count; i++)
        {
            float angle = Mathf.DegToRad((i - (Count - 1) / 2f) * SpreadDegrees);
            Body.GetParent().AddChild(new EnemyShot
            {
                Position = Body.Position,
                Velocity = aim.Rotated(angle),
                Gravity = ShotGravity,
                Radius = ShotRadius,
                Damage = Damage,
                Color = ShotColor,
            });
        }
    }

    private Vector2 AimAt(Vector2 offset)
    {
        if (ShotGravity <= 0f)
            return offset.Normalized() * ShotSpeed;
        // 정해진 시간 뒤에 목표에 떨어지도록 위로 띄운다.
        float time = Mathf.Max(0.7f, offset.Length() / ShotSpeed);
        return new Vector2(offset.X / time, offset.Y / time - ShotGravity * time / 2f);
    }
}
