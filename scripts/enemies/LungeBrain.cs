using Godot;

namespace Fisola;

/// <summary>돌아다니다가 플레이어를 보면 멈춰서 신호를 준 뒤, 그 자리를 향해 곧게 덮친다. 물속과 하늘에서 모두 쓴다.</summary>
public partial class LungeBrain : SwimBrain
{
    private enum Phase { Roam, Warn, Lunge, Rest }

    [Export] public float LungeRadius = 120f;
    [Export] public float LungeSpeed = 260f;
    [Export] public float LungeTime = 0.5f;
    [Export] public float WarnTime = 0.5f;
    [Export] public float RestTime = 1.4f;

    private Phase _phase;
    private float _timer;
    private Vector2 _aim;

    public override Vector2? Burst => _phase == Phase.Lunge ? _aim * LungeSpeed : null;
    public override bool IsThreatening => _phase == Phase.Warn;

    public override void Restart()
    {
        base.Restart();
        _phase = Phase.Roam;
    }

    protected override void Think(CharacterBody2D body, float delta)
    {
        _timer -= delta;
        switch (_phase)
        {
            case Phase.Warn:
                Direction = Vector2.Zero;
                if (_timer <= 0f)
                    Begin(Phase.Lunge, LungeTime);
                return;
            case Phase.Lunge:
                Direction = _aim;
                if (_timer <= 0f || body.IsOnWall() || body.IsOnFloor() || body.IsOnCeiling())
                    Begin(Phase.Rest, RestTime);
                return;
        }

        base.Think(body, delta);
        if (_timer > 0f || EnemySight.Find(body, LungeRadius, OnlyInWater) is not { } target)
            return;
        _aim = (target - body.GlobalPosition).Normalized();
        if (Mathf.Abs(_aim.X) > 0.1f)
            Facing = Mathf.Sign(_aim.X);
        Begin(Phase.Warn, WarnTime);
    }

    private void Begin(Phase phase, float time)
    {
        _phase = phase;
        _timer = time;
    }
}
