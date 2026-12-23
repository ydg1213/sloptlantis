using Godot;

namespace Fisola;

/// <summary>창끝을 플레이어에게 겨눈 뒤 그 방향으로 몸을 날려 찌른다. 겨눔이 굳으면 옆으로 비킨다.</summary>
public partial class SpearLungeMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    /// <summary>창이 찌르는 범위. Fighter의 자식이어야 한다.</summary>
    [Export] public StrikeZone Spear { get; set; }
    [Export] public float AimTime = 0.5f;
    [Export] public float LockTime = 0.6f;
    [Export] public float Speed = 400f;
    [Export] public float LungeTime = 0.45f;
    [Export] public float RestTime = 0.7f;
    [Export] public int Lunges = 1;
    [Export] public int EnragedLunges = 2;
    [Export] public float SpearLength = 46f;
    [Export] public StringName AimPose = "";
    [Export] public StringName ThrustPose = "";

    private AimLine _line;
    private Vector2 _way;
    private float _began;
    private int _left;

    protected override void OnBegin()
    {
        _left = Enraged ? EnragedLunges : Lunges;
        Aim();
    }

    protected override bool Step(float delta)
    {
        float t = Time - _began;
        if (t < AimTime + LockTime)
        {
            bool locked = t >= AimTime;
            if (!locked)
            {
                Fighter.FaceTowards(Stage.PlayerPosition.X);
                _way = (Stage.PlayerPosition - Fighter.GlobalPosition).Normalized();
            }
            if (Passed(_began + AimTime))
            {
                Fighter.Threatening = true;
                Warn();
            }
            _line.Aim(Fighter.GlobalPosition, _way, t / AimTime, locked);
            return false;
        }
        if (Passed(_began + AimTime + LockTime))
            Thrust();
        if (t < AimTime + LockTime + LungeTime)
        {
            var next = Fighter.GlobalPosition + _way * Speed * delta;
            var inside = Stage.Arena.Grow(-Fighter.HalfHeight);
            Fighter.Velocity = inside.HasPoint(next) || _way.Dot(Stage.Arena.GetCenter() - next) > 0f ? _way * Speed : Vector2.Zero;
            return false;
        }
        if (Passed(_began + AimTime + LockTime + LungeTime))
        {
            Spear.Live = false;
            Fighter.Relax();
        }
        if (t < AimTime + LockTime + LungeTime + RestTime)
            return false;
        if (_left <= 0)
            return true;
        Aim();
        return false;
    }

    private void Aim()
    {
        _left--;
        _began = Time;
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Pose = AimPose;
        _line = Stage.Place(new AimLine(), Fighter.GlobalPosition);
    }

    private void Thrust()
    {
        RemoveLine();
        SoundStrike();
        Fighter.Threatening = false;
        Fighter.Floating = true;
        Fighter.Trailing = true;
        Fighter.Pose = ThrustPose;
        Fighter.Body.Live = true;
        Spear.Position = _way * SpearLength;
        Spear.Live = true;
        Splash.Burst(Fighter, -_way, 18, 140f, new Color(0.85f, 0.97f, 1f), 0f, 0f, 50f);
    }

    public override void Cancel()
    {
        RemoveLine();
        Spear.Live = false;
        Fighter.Relax();
    }

    private void RemoveLine()
    {
        if (IsInstanceValid(_line))
            _line.QueueFree();
        _line = null;
    }
}
