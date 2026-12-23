using Godot;

namespace Fisola;

/// <summary>순찰하다가 같은 높이의 플레이어를 보면 멈춰서 신호를 준 뒤 곧게 돌진한다. 돌진 뒤에는 잠시 쉰다.</summary>
public partial class ChargeBrain : WalkPatrolBrain
{
    private enum Phase { Patrol, Warn, Charge, Rest }

    [Export] public float SightRadius = 130f;
    /// <summary>플레이어와 높이 차이가 이보다 크면 돌진하지 않는다.</summary>
    [Export] public float SightHeight = 24f;
    [Export] public float WarnTime = 0.5f;
    [Export] public float ChargeTime = 0.9f;
    [Export] public float RestTime = 0.9f;
    /// <summary>돌진할 때 걷는 속도에 곱하는 값.</summary>
    [Export] public float ChargeBoost = 3f;

    private Phase _phase;
    private float _timer;

    public override bool IsThreatening => _phase == Phase.Warn;
    public override bool IsAttacking => _phase == Phase.Charge;

    public override void Restart()
    {
        base.Restart();
        _phase = Phase.Patrol;
    }

    protected override void Think(CharacterBody2D body, float delta)
    {
        _timer -= delta;
        switch (_phase)
        {
            case Phase.Patrol:
                Patrol(body);
                if (body.IsOnFloor() && EnemySight.Find(body, SightRadius, false) is { } target
                    && Mathf.Abs(target.Y - body.GlobalPosition.Y) <= SightHeight)
                {
                    Side = target.X >= body.GlobalPosition.X ? 1f : -1f;
                    Facing = Side;
                    Begin(Phase.Warn, WarnTime);
                }
                break;
            case Phase.Warn:
                Direction = Vector2.Zero;
                if (_timer <= 0f)
                    Begin(Phase.Charge, ChargeTime);
                break;
            case Phase.Charge:
                bool blocked = body.IsOnFloor() && IsBlocked(body, Side);
                Direction = blocked ? Vector2.Zero : new Vector2(Side * ChargeBoost, 0f);
                if (blocked || _timer <= 0f)
                    Begin(Phase.Rest, RestTime);
                break;
            default:
                Direction = Vector2.Zero;
                if (_timer <= 0f)
                    _phase = Phase.Patrol;
                break;
        }
    }

    private void Begin(Phase phase, float time)
    {
        _phase = phase;
        _timer = time;
    }
}
