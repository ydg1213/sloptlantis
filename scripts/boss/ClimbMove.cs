using Godot;

namespace Fisola;

/// <summary>
/// 벽을 타고 천장으로 올라가 플레이어 머리 위에서 떨어진다. 천장에 매달려 있을 때 물방울 탄으로 맞히면
/// 발이 미끄러져 뒤집힌 채 떨어진다.
/// </summary>
public partial class ClimbMove : CounterableMove
{
    private enum Part { Run, Up, Across, Hang, Drop, Land }

    [Export] public BossFighter Fighter { get; set; }
    /// <summary>바닥에서 매달릴 곳까지의 높이. 0이면 싸움터 맨 위다.</summary>
    [Export] public float RoofHeight;
    [Export] public float RunSpeed = 230f;
    [Export] public float ClimbSpeed = 260f;
    [Export] public float AcrossSpeed = 150f;
    /// <summary>천장에서 플레이어를 따라다니는 최대 시간.</summary>
    [Export] public float FollowTime = 2.4f;
    [Export] public float WarnTime = 0.85f;
    [Export] public float DropSpeed = 460f;
    [Export] public float WaveSpeed = 180f;
    /// <summary>물결의 재질. GroundWave.Theme을 본다.</summary>
    [Export] public StringName WaveTheme = "wave_fire";
    [Export] public Color WaveColor = new(1f, 0.55f, 0.25f);
    [Export] public float Recovery = 0.9f;
    [Export] public float Impact = 6f;
    [Export] public StringName CrawlPose = "walk";
    [Export] public StringName HangPose = "stand";
    [Export] public StringName LandPose = "stand";
    [Export] public StringName BrokenPose = "flipped";

    private const float Wall = -Mathf.Pi / 2f;
    private const float Ceiling = -Mathf.Pi;

    private Part _part;
    private float _since;
    private float _way;
    private uint _mask;
    private bool _climbing;

    private float Roof => RoofHeight > 0f ? Stage.Floor - RoofHeight : Stage.Arena.Position.Y;
    private float Elapsed => Time - _since;

    public override void _Ready() => Fighter.Shot += OnShot;

    protected override void Prepare()
    {
        // 가까운 벽으로 달린다. 천장에서는 그 반대쪽으로 기어 나온다.
        var at = Fighter.GlobalPosition;
        _way = at.X > Stage.Arena.GetCenter().X ? 1f : -1f;
        Fighter.FaceTowards(at.X + _way * 100f);
        Fighter.Pose = CrawlPose;
        Enter(Part.Run);
    }

    protected override bool Act(float delta)
    {
        var at = Fighter.GlobalPosition;
        float feet = Fighter.HalfHeight;
        switch (_part)
        {
            case Part.Run:
                Fighter.Velocity = new Vector2(_way * RunSpeed, Fighter.Velocity.Y);
                if (Mathf.Abs(at.X - Stage.ClampX(at.X + _way * 1000f, feet + 26f)) < 6f || Elapsed > 2.5f)
                    Grab();
                break;
            case Part.Up:
                Fighter.Footing = Wall;
                Fighter.Velocity = new Vector2(Towards(at.X, Stage.ClampX(at.X + _way * 1000f, feet), 14f), -ClimbSpeed);
                if (at.Y < Roof + feet + 22f)
                    Enter(Part.Across);
                break;
            case Part.Across:
                Fighter.Footing = Ceiling;
                float gap = Stage.ClampX(Stage.PlayerPosition.X, 44f) - at.X;
                Fighter.Velocity = new Vector2(Mathf.Clamp(gap * 6f, -AcrossSpeed, AcrossSpeed), Towards(at.Y, Roof + feet, 14f));
                if (Mathf.Abs(gap) < 8f && Elapsed > 0.35f || Elapsed > FollowTime)
                    Hang();
                break;
            case Part.Hang:
                Fighter.Velocity = new Vector2(0f, Towards(at.Y, Roof + feet, 14f));
                if (Elapsed > WarnTime)
                    Drop();
                break;
            case Part.Drop:
                Fighter.Velocity = new Vector2(0f, DropSpeed);
                // 떨어지는 동안 몸을 뒤집어 발부터 내린다.
                Fighter.Footing = Mathf.MoveToward(Fighter.Footing, 0f, 14f * delta);
                if (Elapsed > 0.05f && Fighter.IsOnFloor())
                    Land();
                break;
            case Part.Land:
                return Elapsed > Recovery;
        }
        return false;
    }

    private static float Towards(float from, float to, float pull) => (to - from) * pull;

    private void Enter(Part part)
    {
        _part = part;
        _since = Time;
    }

    /// <summary>벽에 붙는다. 기어 다니는 동안에는 벽에 부딪히지 않고 정한 길로만 움직인다.</summary>
    private void Grab()
    {
        if (!_climbing)
            _mask = Fighter.CollisionMask;
        _climbing = true;
        Fighter.CollisionMask = 0;
        Fighter.Floating = true;
        Enter(Part.Up);
    }

    private void Hang()
    {
        Fighter.Threatening = true;
        Fighter.Pose = HangPose;
        Warn();
        Splash.Burst(Fighter, Vector2.Down, 10, 40f, WaveColor, 0f, 260f, 60f);
        Enter(Part.Hang);
    }

    private void Drop()
    {
        LetGo();
        Fighter.Threatening = false;
        Fighter.Body.Live = true;
        Fighter.Floating = true;
        Enter(Part.Drop);
    }

    private void Land()
    {
        SoundStrike();
        Fighter.Relax();
        Fighter.Pose = LandPose;
        Stage.Shake(Impact, 0.35f);
        foreach (float side in new[] { -1f, 1f })
            Stage.Place(new GroundWave { Speed = WaveSpeed * side, Theme = WaveTheme }, new Vector2(Fighter.GlobalPosition.X + side * 32f, Stage.Floor));
        Splash.Burst(Fighter, Vector2.Up, 24, 140f, WaveColor.Lightened(0.3f), Fighter.HalfHeight, 220f, 80f);
        Enter(Part.Land);
    }

    private void LetGo()
    {
        if (_climbing)
            Fighter.CollisionMask = _mask;
        _climbing = false;
    }

    private void OnShot()
    {
        if (Running && _part is Part.Across or Part.Hang)
            Break();
    }

    protected override void OnBroken()
    {
        LetGo();
        Fighter.Relax();
        Fighter.Pose = BrokenPose;
        Fighter.Velocity = new Vector2(0f, 60f);
        Splash.Burst(Fighter, Vector2.Up, 20, 120f, new Color(0.7f, 0.9f, 1f), 0f, 200f, 120f);
    }

    protected override void CleanUp()
    {
        LetGo();
        Fighter.Relax();
    }
}
