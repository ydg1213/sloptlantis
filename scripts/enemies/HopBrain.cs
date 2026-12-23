using Godot;

namespace Fisola;

/// <summary>멈췄다가 폴짝 뛰어 움직인다. 플레이어가 보이면 그쪽으로 뛴다.</summary>
public partial class HopBrain : WalkPatrolBrain
{
    [Export] public float SightRadius = 120f;
    [Export] public float Interval = 1.1f;
    /// <summary>뛰기 전에 신호를 주는 시간.</summary>
    [Export] public float WarnTime = 0.3f;

    private float _timer;
    private bool _jump;
    private bool _airborne;

    public override bool JumpPressed => _jump;
    public override bool IsThreatening => _timer <= WarnTime && Direction == Vector2.Zero;
    public override bool IsAttacking => _airborne;

    public override void Setup(CharacterBody2D body)
    {
        base.Setup(body);
        _timer = Interval;
    }

    public override void Restart()
    {
        base.Restart();
        _timer = Interval;
        _jump = false;
        _airborne = false;
    }

    protected override void Think(CharacterBody2D body, float delta)
    {
        _jump = false;
        _airborne = !body.IsOnFloor();
        if (_airborne)
            return;

        Direction = Vector2.Zero;
        _timer -= delta;
        if (_timer > 0f)
            return;

        _timer = Interval;
        Patrol(body);
        if (EnemySight.Find(body, SightRadius, false) is { } target)
        {
            float side = target.X >= body.GlobalPosition.X ? 1f : -1f;
            if (!IsBlocked(body, side))
                Direction = new Vector2(side, 0f);
        }
        _jump = true;
    }
}
