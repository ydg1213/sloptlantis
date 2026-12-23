using Godot;

namespace Fisola;

/// <summary>
/// 닻을 플레이어가 있던 자리로 던져 바닥에 박고, 사슬을 당겨 바닥을 쓸며 되가져온다.
/// 박혀 있는 닻을 센 공격으로 때리면 당기던 선장이 끌려와 넘어진다.
/// </summary>
public partial class AnchorThrowMove : CounterableMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public Texture2D AnchorArt { get; set; }
    [Export] public float AnchorScale = 0.5f;
    [Export] public float WarnTime = 0.7f;
    [Export] public float FlightTime = 0.36f;
    /// <summary>닻이 박혀 있는 시간. 끝나기 PullWarnTime 전에 사슬이 팽팽해지며 알린다.</summary>
    [Export] public float StuckTime = 1.9f;
    [Export] public float PullWarnTime = 0.6f;
    [Export] public float PullSpeed = 380f;
    [Export] public float Recovery = 0.7f;
    /// <summary>이보다 센 공격이어야 닻을 쳐서 넘어뜨린다. 차징 공격의 피해량이다.</summary>
    [Export] public int CounterDamage = 3;
    /// <summary>손의 자리. X는 앞쪽이다.</summary>
    [Export] public Vector2 Hand = new(30f, -4f);
    [Export] public StringName WarnPose = "wind";
    [Export] public StringName ThrowPose = "throw";
    [Export] public StringName PullPose = "pull";
    [Export] public StringName BrokenPose = "fallen";

    private ThrownAnchor _anchor;
    private Vector2 _from;
    private Vector2 _target;
    private float _caught;

    private Vector2 HandPosition => Fighter.GlobalPosition + new Vector2(Hand.X * Fighter.Facing, Hand.Y);
    private float Landing => WarnTime + FlightTime;
    private float Pulling => Landing + StuckTime;

    protected override void Prepare()
    {
        _caught = -1f;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Threatening = true;
        Fighter.Pose = WarnPose;
        Warn();
    }

    protected override bool Act(float delta)
    {
        if (_caught >= 0f)
            return Time > _caught + Recovery;
        if (Time < WarnTime)
        {
            Fighter.FaceTowards(Stage.PlayerPosition.X);
            return false;
        }
        if (Passed(WarnTime))
            Throw();
        if (Time < Landing)
        {
            float t = (Time - WarnTime) / FlightTime;
            _anchor.GlobalPosition = _from.Lerp(_target, t) + new Vector2(0f, -40f * Mathf.Sin(t * Mathf.Pi));
            _anchor.Tilt = Fighter.Facing * Mathf.Lerp(-1.5f, 0.25f, t);
            return false;
        }
        if (Passed(Landing))
            Stick();
        if (Passed(Landing + 0.3f))
            Fighter.Pose = PullPose;
        if (Passed(Pulling - PullWarnTime))
        {
            Warn();
            Fighter.Threatening = true;
            _anchor.Taut = true;
        }
        if (Passed(Pulling))
        {
            Fighter.Threatening = false;
            SoundStrike();
            _anchor.Dig(false);
            _anchor.Blade.Live = true;
        }
        if (Time > Pulling)
            Drag(delta);
        return false;
    }

    private void Throw()
    {
        Fighter.Threatening = false;
        Fighter.Pose = ThrowPose;
        SoundStrike();
        _from = HandPosition;
        _target = new Vector2(Stage.ClampX(Stage.PlayerPosition.X, 24f), Stage.Floor);
        // 발밑에 던지면 되가져올 거리가 없으므로 조금 앞에 박는다.
        if (Mathf.Abs(_target.X - _from.X) < 60f)
            _target.X = Stage.ClampX(_from.X + Fighter.Facing * 60f, 24f);
        _anchor = Stage.Place(new ThrownAnchor { Art = AnchorArt, ArtScale = AnchorScale, Hand = () => HandPosition }, _from);
        _anchor.Struck += OnAnchorStruck;
        _anchor.Blade.Live = true;
    }

    private void Stick()
    {
        _anchor.GlobalPosition = _target;
        _anchor.Tilt = Fighter.Facing * 0.25f;
        _anchor.Blade.Live = false;
        _anchor.Dig(true);
        Stage.Shake(4f, 0.25f);
        Stage.Dust(_target.X, 0f, 18, 120f);
    }

    private void Drag(float delta)
    {
        float home = HandPosition.X;
        float x = Mathf.MoveToward(_anchor.GlobalPosition.X, home, PullSpeed * delta);
        _anchor.GlobalPosition = new Vector2(x, Stage.Floor);
        _anchor.Tilt = Mathf.Lerp(_anchor.Tilt, Fighter.Facing * 1.1f, 0.2f);
        Stage.Dust(x, Fighter.Facing, 1, 60f);
        if (Mathf.Abs(x - home) > 2f)
            return;
        _caught = Time;
        RemoveAnchor();
        Fighter.Pose = "";
    }

    private void OnAnchorStruck(int amount)
    {
        if (amount >= CounterDamage)
            Break();
    }

    protected override void OnBroken()
    {
        Fighter.Threatening = false;
        Fighter.Pose = BrokenPose;
        // 팽팽하던 사슬에 끌려온다.
        Fighter.Velocity = new Vector2(Mathf.Sign(_anchor.GlobalPosition.X - Fighter.GlobalPosition.X) * 230f, -150f);
        Stage.Shake(6f, 0.35f);
        Splash.Burst(Fighter, Vector2.Up, 30, 190f, new Color(1f, 0.85f, 0.5f), 0f, 260f, 80f, _anchor.GlobalPosition);
    }

    protected override void Reel(float delta) =>
        Fighter.Velocity = new Vector2(Mathf.MoveToward(Fighter.Velocity.X, 0f, 260f * delta), Fighter.Velocity.Y);

    protected override void CleanUp()
    {
        RemoveAnchor();
        Fighter.Relax();
    }

    private void RemoveAnchor()
    {
        if (IsInstanceValid(_anchor))
            _anchor.QueueFree();
        _anchor = null;
    }
}
