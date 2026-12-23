using Godot;

namespace Fisola;

/// <summary>
/// 껍데기에 숨었다가 싸움터를 튕기며 굴러다닌다. 숨어 있는 동안 에코 소나를 쏘면 놀라 튀어나와 무방비가 되고,
/// 껍데기에 갇혀 있던 공기가 새어 나와 일회용 숨구멍이 생긴다.
/// </summary>
public partial class ShellRollMove : CounterableMove
{
    [Export] public BossFighter Fighter { get; set; }
    /// <summary>소나에 놀라는 자리.</summary>
    [Export] public EchoSpot Ear { get; set; }
    [Export] public float HideTime = 1.5f;
    /// <summary>구를 방향이 정해진 뒤 구르기까지의 시간. HideTime에 들어 있다.</summary>
    [Export] public float LockTime = 0.45f;
    [Export] public float Speed = 215f;
    [Export] public float EnragedSpeed = 235f;
    [Export] public float Radius = 27f;
    /// <summary>벽에 이만큼 튕긴 뒤 멈춘다.</summary>
    [Export] public int Bounces = 4;
    [Export] public float MaxTime = 6f;
    [Export] public float Recovery = 0.8f;
    /// <summary>숨구멍이 보스에게서 떨어져 생기는 높이.</summary>
    [Export] public float AirHeight = 62f;
    [Export] public StringName HidePose = "hide";
    [Export] public StringName RollPose = "roll";
    [Export] public StringName BrokenPose = "pop";

    private AimLine _line;
    private SingleBreathHole _air;
    private Vector2 _way;
    private int _bounced;
    private float _stopped;

    public override void _Ready() => Ear.Heard += OnHeard;

    protected override void Prepare()
    {
        _bounced = 0;
        _stopped = -1f;
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Pose = HidePose;
        _line = Stage.Place(new AimLine(), Fighter.GlobalPosition);
    }

    protected override bool Act(float delta)
    {
        if (_stopped >= 0f)
            return Time > _stopped + Recovery;
        bool locked = Time >= HideTime - LockTime;
        if (Time < HideTime)
        {
            if (!locked)
                _way = (Stage.PlayerPosition - Fighter.GlobalPosition).Normalized();
            if (Passed(HideTime - LockTime))
            {
                Fighter.Threatening = true;
                Warn();
            }
            _line.Aim(Fighter.GlobalPosition, _way, Time / (HideTime - LockTime), locked);
            return false;
        }
        if (Passed(HideTime))
            StartRolling();
        Roll();
        if (_bounced > Bounces || Time > HideTime + MaxTime)
        {
            _stopped = Time;
            Fighter.Relax();
        }
        return false;
    }

    private void StartRolling()
    {
        RemoveLine();
        SoundStrike();
        Fighter.Threatening = false;
        Fighter.Floating = true;
        Fighter.Pose = RollPose;
        Fighter.Body.Live = true;
    }

    private void Roll()
    {
        // 몸이 벽에 비벼지지 않게 싸움터 안쪽에서 미리 튕긴다.
        var inside = Stage.Arena.Grow(-Radius);
        var at = Fighter.GlobalPosition;
        bool side = at.X < inside.Position.X && _way.X < 0f || at.X > inside.End.X && _way.X > 0f;
        bool level = at.Y < inside.Position.Y && _way.Y < 0f || at.Y > inside.End.Y && _way.Y > 0f;
        if (side)
            _way.X = -_way.X;
        if (level)
            _way.Y = -_way.Y;
        if (side || level)
        {
            _bounced++;
            Stage.Shake(3f, 0.18f);
            Splash.Burst(Fighter, _way, 12, 110f, new Color(0.75f, 0.6f, 0.45f), 0f, 60f, 70f);
        }
        if (Mathf.Abs(_way.X) > 0.1f)
            Fighter.FaceTowards(at.X + _way.X * 50f);
        Fighter.Velocity = _way * (Enraged ? EnragedSpeed : Speed);
    }

    private void OnHeard()
    {
        if (Running && Time < HideTime)
            Break();
    }

    protected override void OnBroken()
    {
        RemoveLine();
        Fighter.Relax();
        Fighter.Pose = BrokenPose;
        Fighter.Velocity = new Vector2(-Fighter.Facing * 60f, -210f);
        if (IsInstanceValid(_air))
            _air.QueueFree();
        _air = Stage.Place(new SingleBreathHole(), Fighter.GlobalPosition + new Vector2(-Fighter.Facing * 46f, -AirHeight));
        Splash.Burst(Fighter, Vector2.Up, 30, 120f, new Color(0.85f, 0.97f, 1f), 0f, -80f, 120f);
    }

    protected override void Reel(float delta) =>
        Fighter.Velocity = new Vector2(Mathf.MoveToward(Fighter.Velocity.X, 0f, 120f * delta), Fighter.Velocity.Y);

    protected override void CleanUp()
    {
        RemoveLine();
        Fighter.Relax();
    }

    private void RemoveLine()
    {
        if (IsInstanceValid(_line))
            _line.QueueFree();
        _line = null;
    }
}
