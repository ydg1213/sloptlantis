using Godot;

namespace Fisola;

/// <summary>
/// 뿔을 세워 막는 자세를 잡는다. 막는 동안 때리면 다치지 않고 곧바로 되찌른다.
/// 때리지 않고 기다리면 스스로 자세를 풀고 찌르는데, 그 뒤의 틈이 더 길다.
/// </summary>
public partial class HornGuardMove : BossMove
{
    [Export] public SwimmerBody Body { get; set; }
    [Export] public float GuardTime = 1.5f;
    [Export] public float WarnTime = 0.5f;
    [Export] public float ThrustSpeed = 400f;
    [Export] public float ThrustTime = 0.4f;
    /// <summary>되찌른 뒤의 틈과, 기다려서 헛찌르게 했을 때의 틈.</summary>
    [Export] public float Recovery = 0.6f;
    [Export] public float BaitedRecovery = 1.7f;
    /// <summary>막아 냈을 때 나는 소리.</summary>
    [Export] public SoundEffect ParrySound { get; set; }

    private float _thrustAt;
    private float _missedAt;
    private bool _parried;
    private bool _running;

    public override void _Ready() => Body.Struck += OnStruck;

    protected override void OnBegin()
    {
        _running = true;
        _parried = false;
        _missedAt = -1f;
        _thrustAt = GuardTime + WarnTime;
        Body.Pose = "guard";
        Body.SetGuarded(true);
    }

    protected override bool Step(float delta)
    {
        if (Passed(_thrustAt - WarnTime))
            Aim();
        if (Time < _thrustAt)
        {
            // 겨눔이 굳은 뒤에는 방향을 바꾸지 않는다.
            if (Time < _thrustAt - WarnTime)
                Body.Steer(Stage.PlayerPosition, 25f, 4f, delta);
            else
                Body.Push(-Vector2.FromAngle(Body.Heading) * 26f);
            return false;
        }
        if (Passed(_thrustAt))
        {
            SoundStrike();
            Body.Threatening = false;
            Body.Pose = "thrust";
            Body.Bite.Live = true;
        }
        if (_missedAt < 0f && Time < _thrustAt + ThrustTime && !(Body.Blocked && Time > _thrustAt + 0.1f))
        {
            Body.Push(Vector2.FromAngle(Body.Heading) * ThrustSpeed);
            return false;
        }
        if (_missedAt < 0f)
        {
            _missedAt = Time;
            Body.Bite.Live = false;
            Body.Pose = "closed";
        }
        Body.Push(Body.Velocity.MoveToward(Vector2.Zero, 900f * delta));
        if (Time < _missedAt + (_parried ? Recovery : BaitedRecovery))
            return false;
        Finish();
        return true;
    }

    private void Aim()
    {
        Body.SetGuarded(false);
        Body.Threatening = true;
        Body.Pose = "charge";
        Warn();
    }

    private void OnStruck(int amount)
    {
        if (!_running || _parried || Time >= _thrustAt - WarnTime)
            return;
        _parried = true;
        Stage.Sound(ParrySound);
        Stage.Place(new ShockRing { Radius = 46f, Duration = 0.3f, Color = new Color(0.8f, 0.95f, 1f) }, Body.Bite.GlobalPosition);
        // 다음 프레임에 겨누도록 시각을 앞당긴다.
        _thrustAt = Time + WarnTime + 0.02f;
    }

    private void Finish()
    {
        _running = false;
        Body.Relax();
    }

    public override void Cancel() => Finish();
}
