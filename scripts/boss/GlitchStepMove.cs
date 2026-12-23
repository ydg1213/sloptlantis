using Godot;

namespace Fisola;

/// <summary>
/// 깨진 화면처럼 지직거리며 사라졌다가 플레이어 위에서 나타나 내리꽂힌다. 나타날 자리는 미리 지직거린다.
/// </summary>
public partial class GlitchStepMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public StringName FadePose = "roar";
    [Export] public StringName DropPose = "slam";
    [Export] public float FadeTime = 0.45f;
    /// <summary>FadeTime 가운데 몸이 깨져 흩어지는 데 쓰는 시간. 그 전까지는 붉게 깜빡인다.</summary>
    [Export] public float BreakTime = 0.32f;
    /// <summary>나타날 자리가 정해진 뒤 나타나기까지의 시간.</summary>
    [Export] public float WarnTime = 0.7f;
    [Export] public float HangTime = 0.27f;
    /// <summary>바닥에서 떠 있는 높이. 예고가 화면 안에 보일 만큼 낮아야 한다.</summary>
    [Export] public float Height = 62f;
    [Export] public float DropSpeed = 520f;
    [Export] public float WaveSpeed = 190f;
    [Export] public float Recovery = 0.9f;
    [ExportGroup("그림")]
    [Export] public SpriteFrames BodyArt { get; set; }
    [Export] public StringName BreakAnimation = "vanish";
    [Export] public StringName FormAnimation = "form";
    [Export] public SpriteFrames WaveArt { get; set; }
    [Export] public Texture2D Grains { get; set; }

    private GlitchGhost _ghost;
    private float _landed;

    protected override void OnBegin()
    {
        _landed = -1f;
        Fighter.Velocity = Vector2.Zero;
        Fighter.Pose = FadePose;
        Fighter.Threatening = true;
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

        float appear = FadeTime + WarnTime;
        if (Passed(FadeTime - BreakTime))
        {
            Fighter.Threatening = false;
            Fighter.Visible = false;
            ShowGhost(BreakAnimation, BreakTime);
        }
        if (Passed(FadeTime))
        {
            Fighter.Floating = true;
            Fighter.GlobalPosition = new Vector2(Stage.ClampX(Stage.PlayerPosition.X, 44f), Stage.Floor - Fighter.HalfHeight - Height);
            ShowGhost(FormAnimation, WarnTime);
            Warn();
        }
        if (Passed(appear))
        {
            Fighter.Visible = true;
            Fighter.Pose = DropPose;
            RemoveGhost();
            GlitchPaint.Burst(Fighter, Grains, Fighter.GlobalPosition, Vector2.Up, 16, 110f);
        }
        if (Time > appear + HangTime)
        {
            Fighter.Body.Live = true;
            Fighter.Velocity = new Vector2(0f, DropSpeed);
            if (Time > appear + HangTime + 0.05f && Fighter.IsOnFloor())
                Land();
        }
        return false;
    }

    private void Land()
    {
        _landed = Time;
        SoundStrike();
        Fighter.Relax();
        Fighter.Pose = DropPose;
        foreach (float side in new[] { -1f, 1f })
            Stage.Place(new GroundWave { Speed = WaveSpeed * side, Art = WaveArt }, new Vector2(Fighter.GlobalPosition.X + side * 34f, Stage.Floor));
        GlitchPaint.Burst(Fighter, Grains, Fighter.GlobalPosition + new Vector2(0f, Fighter.HalfHeight), Vector2.Up, 26, 170f, 240f, 80f);
    }

    private void ShowGhost(StringName animation, float duration)
    {
        RemoveGhost();
        _ghost = Stage.Place(GlitchGhost.Of(Fighter.Sprite, Fighter.Facing < 0f, BodyArt, animation, duration), Fighter.GlobalPosition);
    }

    private void RemoveGhost()
    {
        if (IsInstanceValid(_ghost))
            _ghost.QueueFree();
        _ghost = null;
    }

    public override void Cancel()
    {
        RemoveGhost();
        Fighter.Visible = true;
        Fighter.Relax();
    }
}
