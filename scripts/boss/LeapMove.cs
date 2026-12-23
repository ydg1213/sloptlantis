using Godot;

namespace Fisola;

/// <summary>플레이어가 있던 자리로 뛰어들어 내리친다. 착지하면 양쪽으로 물결이 퍼진다.</summary>
public partial class LeapMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public float WarnTime = 0.45f;
    [Export] public float AirTime = 0.75f;
    [Export] public float WaveSpeed = 200f;
    /// <summary>물결의 재질. GroundWave.Theme을 본다.</summary>
    [Export] public StringName WaveTheme = "wave_water";
    [Export] public float Recovery = 0.7f;

    [Export] public StringName WarnPose = "";
    [Export] public StringName AirPose = "";
    [Export] public StringName LandPose = "";

    private float _landed;

    protected override void OnBegin()
    {
        _landed = -1f;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Threatening = true;
        Fighter.Lean = -0.25f;
        Fighter.Pose = WarnPose;
        Warn();
    }

    protected override bool Step(float delta)
    {
        if (_landed >= 0f)
        {
            if (Time < _landed + Recovery)
                return false;
            Fighter.Relax();
            return true;
        }
        if (Passed(WarnTime))
        {
            float x = Stage.ClampX(Stage.PlayerPosition.X, 24f);
            Fighter.Threatening = false;
            Fighter.Body.Live = true;
            Fighter.Lean = 0.3f;
            Fighter.Pose = AirPose;
            Fighter.Velocity = new Vector2((x - Fighter.GlobalPosition.X) / AirTime, -Fighter.Gravity * AirTime / 2f);
        }
        else if (Time > WarnTime + 0.1f && Fighter.IsOnFloor())
        {
            _landed = Time;
            SoundStrike();
            Fighter.Relax();
            Fighter.Lean = 0.2f;
            Fighter.Pose = LandPose;
            foreach (float side in new[] { -1f, 1f })
                Stage.Place(new GroundWave { Speed = WaveSpeed * side, Theme = WaveTheme },
                    new Vector2(Fighter.GlobalPosition.X + side * 16f, Stage.Floor));
            Splash.Burst(Fighter, Vector2.Up, 18, 110f, new Color(0.7f, 0.7f, 1f), Fighter.HalfHeight, 200f, 80f);
        }
        return false;
    }

    public override void Cancel() => Fighter.Relax();
}
