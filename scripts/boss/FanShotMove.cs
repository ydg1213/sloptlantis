using Godot;

namespace Fisola;

/// <summary>
/// 길게 뒷걸음질로 뛰며 부채꼴로 총알을 쏘고, 발로 버티며 멈추는 순간 한 번 더 쏜다. 총알 사이로 빠져나가거나 따라붙어 때린다.
/// 등 뒤가 벽이면 먼저 플레이어 옆의 넓은 쪽으로 뛰어 자리를 만든다.
/// </summary>
public partial class FanShotMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }

    [ExportGroup("Bullets")]
    [Export] public int StepShots = 5;
    [Export] public int LandShots = 3;
    /// <summary>탄 사이의 각도. 뒷걸음에 쏘는 탄은 사이로 빠져나갈 수 있게 더 벌린다.</summary>
    [Export] public float StepSpreadDegrees = 24f;
    [Export] public float LandSpreadDegrees = 16f;
    [Export] public float ShotSpeed = 235f;
    /// <summary>총알이 날아가는 시간(초). 벽이나 바닥에 닿으면 먼저 부서진다.</summary>
    [Export] public float ShotLife = 6f;
    [Export] public Color ShotColor = new(0.35f, 0.85f, 1f);
    /// <summary>총알이 나가는 자리. 몸 가운데에서 본 거리이고 X는 앞쪽이다.</summary>
    [Export] public Vector2 Muzzle = new(14f, -8f);

    [ExportGroup("Backstep")]
    [Export] public int MaxSteps = 2;
    [Export] public float StepDistance = 170f;
    [Export] public float StepTime = 0.4f;
    /// <summary>뒷걸음이 땅에서 뜨는 높이. 낮을수록 땅을 스치며 미끄러진다.</summary>
    [Export] public float StepHeight = 7f;
    [Export] public float CoilTime = 0.3f;
    /// <summary>뛴 뒤 쏘기까지, 내려선 뒤 다시 쏘기까지의 시간.</summary>
    [Export] public float StepShotDelay = 0.17f;
    [Export] public float LandShotDelay = 0.26f;
    /// <summary>내려선 뒤 다음 뒷걸음이나 끝까지의 시간.</summary>
    [Export] public float LandTime = 0.52f;
    /// <summary>등 뒤에 이만큼도 없으면 먼저 자리를 옮긴다.</summary>
    [Export] public float NeededRoom = 120f;
    [Export] public float LeapTime = 0.46f;
    /// <summary>자리를 옮길 때 플레이어에게서 떨어져 내려서는 거리.</summary>
    [Export] public float LeapGap = 60f;
    [Export] public float Impact;

    [ExportGroup("Poses")]
    [Export] public StringName CoilPose = "";
    [Export] public StringName LeapPose = "";
    [Export] public StringName StepPose = "";
    [Export] public StringName StepCastPose = "";
    [Export] public StringName LandPose = "";
    [Export] public StringName LandCastPose = "";

    /// <summary>벽에 몸이 닿지 않게 남기는 거리.</summary>
    private const float WallMargin = 22f;
    /// <summary>총알이 나가기 조금 전에 팔을 뻗기 시작한다.</summary>
    private const float CastLead = 0.07f;

    private enum Part { Coil, Leap, Step, Land }

    private Part _part;
    private float _began;
    private int _steps;
    private float _speed;
    private bool _leaping;

    protected override void OnBegin()
    {
        _steps = 0;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        _leaping = RoomBehind(Fighter.GlobalPosition.X, -Fighter.Facing) < NeededRoom && RoomBesidePlayer(out _) > RoomBehind(Fighter.GlobalPosition.X, -Fighter.Facing);
        Coil();
    }

    protected override bool Step(float delta)
    {
        float since = Time - _began;
        switch (_part)
        {
            case Part.Coil when since >= CoilTime:
                if (_leaping)
                    Leap();
                else
                    StepBack();
                break;
            case Part.Leap when since >= LeapTime:
                _leaping = false;
                Stage.Dust(Fighter.GlobalPosition.X, 0f, 10, 80f);
                Fighter.FaceTowards(Stage.PlayerPosition.X);
                Coil();
                break;
            case Part.Step:
                Fighter.Velocity = new Vector2(_speed, Fighter.Velocity.Y);
                if (since >= StepShotDelay - CastLead)
                    Fighter.Pose = StepCastPose;
                if (Passed(_began + StepShotDelay))
                    Fire(StepShots, StepSpreadDegrees);
                if (since >= StepTime)
                    Land();
                break;
            case Part.Land:
                // 발로 버티며 미끄러지다 선다.
                Fighter.Velocity = new Vector2(Mathf.MoveToward(Fighter.Velocity.X, 0f, Mathf.Abs(_speed) * delta / 0.2f), Fighter.Velocity.Y);
                if (since >= LandShotDelay - CastLead)
                    Fighter.Pose = LandCastPose;
                Fighter.Threatening = since < LandShotDelay;
                if (Passed(_began + LandShotDelay))
                    Fire(LandShots, LandSpreadDegrees);
                if (since < LandTime)
                    break;
                if (_steps < MaxSteps && RoomBehind(Fighter.GlobalPosition.X, -Fighter.Facing) > StepDistance * 0.5f)
                {
                    StepBack();
                    break;
                }
                Fighter.Relax();
                return true;
        }
        return false;
    }

    private void Enter(Part part, StringName pose)
    {
        _part = part;
        _began = Time;
        Fighter.Pose = pose;
    }

    private void Coil()
    {
        Enter(Part.Coil, CoilPose);
        Fighter.Trailing = false;
        Fighter.Threatening = !_leaping;
        if (!_leaping)
            Warn();
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
    }

    /// <summary>플레이어를 사이에 두고 넓은 쪽으로 뛰어넘는다.</summary>
    private void Leap()
    {
        Enter(Part.Leap, LeapPose);
        RoomBesidePlayer(out float landing);
        // 정한 시간 뒤에 바닥에 닿도록 뛴다.
        Fighter.Velocity = new Vector2((landing - Fighter.GlobalPosition.X) / LeapTime, -Fighter.Gravity * LeapTime / 2f);
    }

    private void StepBack()
    {
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Enter(Part.Step, StepPose);
        _steps++;
        Fighter.Threatening = false;
        Fighter.Trailing = true;
        float distance = Mathf.Min(StepDistance, RoomBehind(Fighter.GlobalPosition.X, -Fighter.Facing));
        _speed = -Fighter.Facing * distance / StepTime;
        Fighter.Velocity = new Vector2(_speed, -Mathf.Sqrt(2f * Fighter.Gravity * StepHeight));
        Stage.Dust(Fighter.GlobalPosition.X, Fighter.Facing, 10, 120f);
    }

    private void Land()
    {
        Enter(Part.Land, LandPose);
        Warn();
        Fighter.Trailing = false;
        Stage.Dust(Fighter.GlobalPosition.X, -Fighter.Facing, 8, 90f);
    }

    private float RoomBehind(float x, float way) =>
        Mathf.Max(0f, way > 0f ? Stage.Arena.End.X - WallMargin - x : x - WallMargin - Stage.Arena.Position.X);

    /// <summary>플레이어 양옆 가운데 등 뒤가 더 넓은 자리와, 그 뒤의 넓이.</summary>
    private float RoomBesidePlayer(out float landing)
    {
        float player = Stage.PlayerPosition.X;
        float way = RoomBehind(player, 1f) >= RoomBehind(player, -1f) ? 1f : -1f;
        landing = Stage.ClampX(player + way * LeapGap, WallMargin);
        return RoomBehind(landing, way);
    }

    private void Fire(int shots, float spread)
    {
        var from = Fighter.GlobalPosition + new Vector2(Fighter.Facing * Muzzle.X, Muzzle.Y);
        SoundStrike();
        Stage.Shake(Impact, 0.16f);
        Splash.Burst(Fighter, new Vector2(Fighter.Facing, 0f), 8, 130f, ShotColor, 0f, 0f, 50f, from);
        var aim = (Stage.PlayerPosition - from).Normalized() * ShotSpeed;
        for (int i = 0; i < shots; i++)
        {
            float offset = i - (shots - 1) / 2f;
            Stage.Place(new BulletShot
            {
                Velocity = aim.Rotated(Mathf.DegToRad(offset * spread)),
                Color = ShotColor,
                LifeTime = ShotLife,
            }, from);
        }
    }

    public override void Cancel() => Fighter.Relax();
}
