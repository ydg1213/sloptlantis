using Godot;

namespace Fisola;

/// <summary>일각고래 기사의 몸. 한 장으로 그린 몸 전체가 나아가는 쪽으로 기운다. 노드 위치가 몸의 가운데다.</summary>
public partial class NarwhalBody : SwimmerBody
{
    /// <summary>몸의 맞는 자리. 몸과 함께 돈다.</summary>
    [Export] public BossHurtbox Hurtbox { get; set; }
    /// <summary>몸 가운데에서 뿔까지의 거리. 돌진할 때 맞는 자리다.</summary>
    [Export] public float HornReach = 34f;
    /// <summary>헤엄 동작이 제 빠르기로 보이는 속도(px/초).</summary>
    [Export] public float StrokeSpeed = 90f;

    /// <summary>벽, 바닥과 몸 가운데 사이에 늘 두는 거리.</summary>
    [Export] public Vector2 Berth = new(44f, 30f);

    private Rect2? _waters;
    private PoseAnimator _animator;
    private Vector2 _size;
    private float _time;
    private float _flip = -1f;

    public override void _Ready()
    {
        _animator = new PoseAnimator(Head);
        _size = Head.Scale;
        Hurtbox.Struck += amount => EmitSignal(SignalName.Struck, amount);
    }

    public override void SetPresent(bool present)
    {
        Visible = present;
        Hurtbox.SetExposed(present);
        SetPhysicsProcess(present);
    }

    /// <summary>기사는 벽을 뚫지 못한다. 싸움터 안쪽에서만 헤엄친다.</summary>
    public override void Confine(Rect2 arena) => _waters = arena.GrowIndividual(-Berth.X, -Berth.Y, -Berth.X, -Berth.Y);

    public override void SetGuarded(bool guarded) => Hurtbox.Guarded = guarded;

    public override void PlaceAt(Vector2 globalPosition, float heading)
    {
        GlobalPosition = globalPosition;
        Heading = heading;
        _flip = SideOf(heading);
        Push(Vector2.Zero);
        _animator.Reset();
        Arrange();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        var wanted = GlobalPosition + Velocity * dt;
        GlobalPosition = _waters is { } waters ? wanted.Clamp(waters.Position, waters.End) : wanted;
        Blocked = GlobalPosition.DistanceSquaredTo(wanted) > 0.01f;
        _flip = Mathf.MoveToward(_flip, SideOf(Heading), 9f * dt);
        Arrange();
    }

    /// <summary>배가 아래로 오는 쪽. 거의 수직일 때는 지금 상태를 지켜 떨지 않게 한다.</summary>
    private float SideOf(float heading)
    {
        float across = Mathf.Cos(heading);
        return Mathf.Abs(across) < 0.2f ? Mathf.Sign(_flip) : Mathf.Sign(across);
    }

    private void Arrange()
    {
        _animator.Show(Pose, Pose == "closed" ? Mathf.Clamp(Velocity.Length() / StrokeSpeed, 0.6f, 2.4f) : 1f);
        // 가만히 떠 있을 때는 물결에 맞춰 천천히 오르내린다.
        Head.Position = new Vector2(0f, Mathf.Sin(_time * 2.2f) * 2f);
        Head.Rotation = Heading;
        Head.Scale = new Vector2(_size.X, _size.Y * (_flip < 0f ? -1f : 1f) * Mathf.Max(Mathf.Abs(_flip), 0.5f));
        Head.Modulate = Tint(_time);
        Hurtbox.Rotation = Heading;
        Bite.Rotation = Heading;
        Bite.Position = Vector2.FromAngle(Heading) * HornReach;
    }
}
