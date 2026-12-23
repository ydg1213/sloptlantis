using Godot;

namespace Fisola;

/// <summary>사슬을 바닥에 깔고 채찍처럼 쳐서 불룩한 물결을 멀리 보낸다. 물결이 발밑에 올 때 뛰어넘는다.</summary>
public partial class ChainSweepMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public float WarnTime = 0.6f;
    /// <summary>두 번째부터의 예고 시간.</summary>
    [Export] public float NextWarnTime = 0.6f;
    [Export] public int Whips = 2;
    [Export] public float Speed = 300f;
    [Export] public float Reach = 360f;
    [Export] public float Hold = 0.3f;
    [Export] public float Recovery = 0.9f;
    [Export] public StringName WarnPose = "raise";
    [Export] public StringName WhipPose = "slam";

    private float _strikeAt;
    private int _left;

    protected override void OnBegin()
    {
        _left = Whips;
        Raise(WarnTime);
    }

    protected override bool Step(float delta)
    {
        if (Passed(_strikeAt))
        {
            Fighter.Threatening = false;
            Fighter.Pose = WhipPose;
            SoundStrike();
            Stage.Shake(2.5f, 0.2f);
            Stage.Place(new ChainWave { Way = Fighter.Facing, Speed = Speed, Reach = Reach },
                new Vector2(Fighter.GlobalPosition.X + Fighter.Facing * 26f, Stage.Floor));
        }
        if (_left > 0)
        {
            if (Time > _strikeAt + Hold)
                Raise(NextWarnTime);
            return false;
        }
        if (Time < _strikeAt + Recovery)
            return false;
        Fighter.Relax();
        return true;
    }

    private void Raise(float warning)
    {
        _left--;
        _strikeAt = Time + warning;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Threatening = true;
        Fighter.Pose = WarnPose;
        Warn();
    }

    public override void Cancel() => Fighter.Relax();
}
