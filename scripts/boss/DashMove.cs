using Godot;

namespace Fisola;

/// <summary>몸을 낮췄다가 플레이어 쪽 벽까지 곧장 돌진한다. 뛰어넘어 피한다. 격노하면 이어서 더 돌진할 수 있다.</summary>
public partial class DashMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public float WarnTime = 0.6f;
    [Export] public float Speed = 360f;
    [Export] public float SpeedUpTime = 0.14f;
    [Export] public float MaxTime = 1.1f;
    /// <summary>멈춘 뒤 쉬는 시간. 때리기 좋은 틈이다.</summary>
    [Export] public float Recovery = 0.6f;
    [Export] public int Dashes = 1;
    [Export] public int EnragedDashes = 1;
    /// <summary>이어지는 돌진 앞의 짧은 준비 시간.</summary>
    [Export] public float NextWarnTime = 0.4f;
    [Export] public StringName WarnPose = "";
    [Export] public StringName DashPose = "";
    /// <summary>멈춘 뒤의 자세.</summary>
    [Export] public StringName TiredPose = "";
    /// <summary>다 미끄러진 뒤 플레이어 쪽으로 몸을 트는 첫 자세. 비워 두면 돌아보지 않는다.</summary>
    [Export] public StringName PivotPose = "";

    /// <summary>멈출 때 미끄러지는 시간. 0이면 그 자리에 바로 선다.</summary>
    [Export] public float SkidTime;
    /// <summary>플레이어에게 이만큼 가까워지면 내지르는 자세와, 내지른 뒤 더 나아가는 시간. 자세를 비워 두면 벽까지 달린다.</summary>
    [Export] public StringName StrikePose = "";
    [Export] public float StrikeRange = 58f;
    [Export] public float StrikeTime = 0.24f;
    /// <summary>내지르거나 벽에 부딪힐 때 화면이 흔들리는 폭. 0이면 흔들지 않고 먼지와 잔상도 없다.</summary>
    [Export] public float Impact;

    /// <summary>돌진하는 동안 앞에서 갈라지는 바람. 없어도 된다.</summary>
    [Export] public RamWave Wave { get; set; }

    /// <summary>몸을 낮추고 달리는 동안의 판정 높이. 발밑은 그대로 두고 위쪽만 낮아진다. 0이면 바꾸지 않는다.</summary>
    [Export] public float LowHeight;

    private const float PivotTime = 0.06f;
    private const float DustInterval = 0.09f;

    private float _struck;
    private float _dust;
    private float _started;
    private float _stopped;
    private int _left;
    private Vector2 _bodySize;
    private Vector2 _bodyAt;
    private bool _low;

    protected override void OnBegin()
    {
        _left = Enraged ? EnragedDashes : Dashes;
        // 처음에는 WarnTime만큼 기다리도록 시작 시각을 맞춘다.
        Prepare(WarnTime);
    }

    private void Prepare(float warning)
    {
        _started = Time + warning;
        _stopped = -1f;
        _struck = -1f;
        _left--;
        _dust = 0f;
        Fighter.Pose = WarnPose;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Threatening = true;
        Warn();
        Fighter.Lean = -0.2f;
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
    }

    protected override bool Step(float delta)
    {
        if (Time < _started)
            return false;
        if (_stopped < 0f)
        {
            Fighter.Threatening = false;
            if (Passed(_started))
            {
                SoundStrike();
                Kick(8, 120f, 0f);
            }
            if (_struck < 0f && !StrikePose.IsEmpty && Mathf.Abs(Stage.PlayerPosition.X - Fighter.GlobalPosition.X) < StrikeRange)
            {
                _struck = Time;
                Kick(12, 150f, Impact * 0.6f);
            }
            Fighter.Pose = _struck >= 0f ? StrikePose : DashPose;
            Fighter.Trailing = Impact > 0f;
            Blow(true);
            Duck(true);
            Fighter.Body.Live = true;
            Fighter.Lean = 0.4f;
            // 처음 한순간만 힘을 모으듯 빨라진다.
            float push = Mathf.Clamp((Time - _started) / SpeedUpTime, 0.25f, 1f);
            Fighter.Velocity = new Vector2(Fighter.Facing * Speed * push, Fighter.Velocity.Y);
            if (Time > _dust + DustInterval)
            {
                _dust = Time;
                Kick(3, 70f, 0f);
            }
            bool crashed = Fighter.IsOnWall() && Time > _started + 0.05f;
            if (crashed || Time > _started + MaxTime || _struck >= 0f && Time > _struck + StrikeTime)
            {
                _stopped = Time;
                Fighter.Relax();
                Blow(false);
                Duck(false);
                if (crashed)
                    Crash();
                Fighter.Pose = _left > 0 ? "" : TiredPose;
                Splash.Burst(Fighter, new Vector2(-Fighter.Facing, -0.5f), 14, 90f, new Color(0.8f, 0.9f, 1f), Fighter.HalfHeight);
            }
            return false;
        }
        if (Time < _stopped + SkidTime)
        {
            // 발로 버티며 미끄러진다. 처음에 많이 줄고 끝에서 천천히 선다.
            float left = 1f - (Time - _stopped) / SkidTime;
            Fighter.Velocity = new Vector2(Fighter.Facing * Speed * 0.6f * left * left, Fighter.Velocity.Y);
            if (Time > _dust + DustInterval * 0.5f)
            {
                _dust = Time;
                Stage.Dust(Fighter.GlobalPosition.X + Fighter.Facing * 14f, Fighter.Facing, 3, 60f);
            }
            return false;
        }
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        if (_left > 0)
        {
            Prepare(NextWarnTime);
            return false;
        }
        if (Passed(_stopped + SkidTime))
            Pivot();
        if (Passed(_stopped + SkidTime + PivotTime))
            Fighter.Pose = TiredPose;
        if (Time < _stopped + Recovery)
            return false;
        Fighter.Relax();
        return true;
    }

    /// <summary>등 뒤의 플레이어를 향해 낮은 자세 그대로 땅을 차며 돌아선다.</summary>
    private void Pivot()
    {
        float before = Fighter.Facing;
        if (PivotPose.IsEmpty)
            return;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        if (Fighter.Facing == before)
            return;
        Fighter.Pose = PivotPose;
        Kick(12, 130f, Impact * 0.5f);
    }

    /// <summary>벽을 들이받으면 돌가루가 튄다.</summary>
    private void Crash()
    {
        if (Impact <= 0f)
            return;
        Stage.Shake(Impact * 1.4f, 0.35f);
        var at = Fighter.GlobalPosition + new Vector2(Fighter.Facing * 18f, -8f);
        Splash.Burst(Fighter, new Vector2(-Fighter.Facing, -0.4f), 22, 150f, new Color(0.78f, 0.72f, 0.86f), 0f, 320f, 55f, at);
    }

    private void Blow(bool on)
    {
        if (Wave != null)
            Wave.Blowing = on;
    }

    private void Duck(bool low)
    {
        if (LowHeight <= 0f || low == _low)
            return;
        _low = low;
        var body = Fighter.Body;
        if (low)
        {
            _bodySize = body.Size;
            _bodyAt = body.Position;
            body.Size = new Vector2(_bodySize.X, LowHeight);
            body.Position = _bodyAt + new Vector2(0f, (_bodySize.Y - LowHeight) / 2f);
            return;
        }
        body.Size = _bodySize;
        body.Position = _bodyAt;
    }

    private void Kick(int dust, float speed, float shake)
    {
        if (Impact <= 0f)
            return;
        Stage.Dust(Fighter.GlobalPosition.X - Fighter.Facing * 12f, -Fighter.Facing, dust, speed);
        Stage.Shake(shake, 0.2f);
    }

    public override void Cancel()
    {
        Blow(false);
        Duck(false);
        Fighter.Relax();
    }
}
