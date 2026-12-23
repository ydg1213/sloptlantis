using Godot;

namespace Fisola;

/// <summary>플레이어 머리 위로 떠올라 따라다니다가 내리꽂힌다. 착지하면 양쪽으로 물결이 퍼진다.</summary>
public partial class DropMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    /// <summary>바닥에서 발까지의 높이.</summary>
    [Export] public float Height = 96f;
    [Export] public float FollowTime = 1.2f;
    [Export] public float FollowSpeed = 230f;
    [Export] public float WarnTime = 0.38f;
    [Export] public float DropSpeed = 560f;
    [Export] public float WaveSpeed = 180f;
    [Export] public float Recovery = 0.8f;
    /// <summary>멈춰서 노리는 자세, 떨어지는 자세, 내려앉은 자세.</summary>
    [Export] public StringName WarnPose = "";
    [Export] public StringName DropPose = "";
    [Export] public StringName LandPose = "";

    /// <summary>뛰어오르기 전에 몸을 낮추는 자세와 시간.</summary>
    [Export] public StringName CoilPose = "";
    [Export] public float CoilTime;
    /// <summary>내리꽂히기 직전에 위로 솟는 속도.</summary>
    [Export] public float WindUpSpeed;
    /// <summary>착지할 때 화면이 흔들리는 폭. 0이면 흔들지 않고 잔상도 없다.</summary>
    [Export] public float Impact;

    private float Hovered => CoilTime + FollowTime;

    private float _landed;

    protected override void OnBegin()
    {
        _landed = -1f;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Velocity = Vector2.Zero;
        Fighter.Pose = CoilPose;
    }

    protected override bool Step(float delta)
    {
        if (_landed >= 0f)
        {
            if (Time <= _landed + Recovery)
                return false;
            Fighter.Relax();
            return true;
        }

        if (Time < CoilTime)
            return false;
        if (Passed(CoilTime))
        {
            Fighter.Floating = true;
            Fighter.Pose = "";
            if (CoilTime > 0f)
                Stage.Dust(Fighter.GlobalPosition.X, 0f, 12, 100f);
        }

        if (Time < Hovered)
        {
            var target = new Vector2(Stage.ClampX(Stage.PlayerPosition.X, 20f), Stage.Floor - Fighter.HalfHeight - Height);
            Fighter.FaceTowards(Stage.PlayerPosition.X);
            Fighter.Velocity = ((target - Fighter.GlobalPosition) * 7f).LimitLength(FollowSpeed);
        }
        else if (Time < Hovered + WarnTime)
        {
            if (!Fighter.Threatening)
                Warn();
            Fighter.Threatening = true;
            Fighter.Pose = WarnPose;
            Fighter.Velocity = new Vector2(0f, -WindUpSpeed * (1f - (Time - Hovered) / WarnTime));
        }
        else
        {
            Fighter.Threatening = false;
            Fighter.Pose = DropPose;
            Fighter.Trailing = Impact > 0f;
            Fighter.Body.Live = true;
            Fighter.Velocity = new Vector2(0f, DropSpeed);
            if (Fighter.IsOnFloor())
                Land();
        }
        return false;
    }

    private void Land()
    {
        _landed = Time;
        Fighter.Relax();
        Fighter.Pose = LandPose;
        SoundStrike();
        var feet = new Vector2(Fighter.GlobalPosition.X, Stage.Floor);
        foreach (float side in new[] { -1f, 1f })
            Stage.Place(new GroundWave { Speed = WaveSpeed * side }, feet + new Vector2(side * 14f, 0f));
        if (Impact > 0f)
        {
            Stage.Shake(Impact, 0.4f);
            Stage.Dust(feet.X - 10f, -1f, 14, 150f);
            Stage.Dust(feet.X + 10f, 1f, 14, 150f);
        }
        Splash.Burst(Fighter, Vector2.Up, 18, 110f, new Color(0.7f, 0.9f, 1f), Fighter.HalfHeight, 200f, 80f);
    }

    public override void Cancel() => Fighter.Relax();
}
