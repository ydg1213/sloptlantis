using Godot;

namespace Fisola;

/// <summary>다가와서 크게 휘두른다. 정해진 횟수만큼 이어서 휘두르며, 되돌려 베는 자세가 있으면 번갈아 쓴다.</summary>
public partial class SwingMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    /// <summary>맞는 범위. Fighter의 자식이어야 한다.</summary>
    [Export] public StrikeZone Swing { get; set; }
    /// <summary>휘두른 자리에 따로 띄울 그림. 자세 그림에 칼빛이 들어 있으면 비워 둔다.</summary>
    [Export] public SpriteFrames EffectFrames { get; set; }
    [Export] public StringName EffectAnimation = "slash_land";
    [Export] public float EffectScale = 0.62f;
    [Export] public Color EffectColor = new(0.8f, 0.7f, 1.2f);
    [Export] public float ApproachSpeed = 130f;
    [Export] public float ApproachTime = 1f;
    [Export] public float Reach = 58f;
    [Export] public float WarnTime = 0.5f;
    [Export] public float SwingTime = 0.18f;
    [Export] public float Recovery = 0.35f;
    [Export] public int Swings = 2;
    [Export] public int EnragedSwings = 2;
    [Export] public StringName ApproachPose = "";
    [Export] public StringName WarnPose = "";
    [Export] public StringName SwingPose = "";
    /// <summary>두 번째, 네 번째에 쓰는 자세. 비워 두면 늘 같은 자세로 휘두른다.</summary>
    [Export] public StringName ReturnWarnPose = "";
    [Export] public StringName ReturnSwingPose = "";
    /// <summary>휘두를 때 화면이 흔들리고 먼지가 이는 세기. 0이면 없다.</summary>
    [Export] public float Impact;
    [Export] public float Lunge = 170f;

    private float _started;
    private int _done;

    protected override void OnBegin()
    {
        _started = -1f;
        _done = 0;
        Fighter.Pose = ApproachPose;
    }

    protected override bool Step(float delta)
    {
        if (_started < 0f)
        {
            float gap = Stage.PlayerPosition.X - Fighter.GlobalPosition.X;
            Fighter.FaceTowards(Stage.PlayerPosition.X);
            Fighter.Walk(Fighter.Facing * ApproachSpeed, delta);
            if (Mathf.Abs(gap) < Reach || Time > ApproachTime)
                WindUp();
            return false;
        }

        float t = Time - _started;
        if (t < WarnTime)
            return false;
        if (t < WarnTime + SwingTime)
        {
            if (!Swing.Live)
                Strike();
            return false;
        }
        Swing.Live = false;
        Fighter.Velocity = new Vector2(Mathf.MoveToward(Fighter.Velocity.X, 0f, 900f * delta), Fighter.Velocity.Y);
        if (t < WarnTime + SwingTime + Recovery)
            return false;
        if (++_done < (Enraged ? EnragedSwings : Swings))
        {
            WindUp();
            return false;
        }
        Fighter.Relax();
        return true;
    }

    private void WindUp()
    {
        _started = Time;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Threatening = true;
        Fighter.Lean = -0.35f;
        Fighter.Pose = Returning ? ReturnWarnPose : WarnPose;
        Warn();
    }

    private void Strike()
    {
        Fighter.Threatening = false;
        Fighter.Lean = 0.45f;
        Fighter.Pose = Returning ? ReturnSwingPose : SwingPose;
        SoundStrike();
        Fighter.Velocity = new Vector2(Fighter.Facing * Lunge, Fighter.Velocity.Y);
        Swing.Position = new Vector2(Mathf.Abs(Swing.Position.X) * Fighter.Facing, Swing.Position.Y);
        Swing.Live = true;
        if (Impact > 0f)
        {
            Stage.Shake(Impact, 0.18f);
            Stage.Dust(Fighter.GlobalPosition.X + Fighter.Facing * 24f, Fighter.Facing, 12, 150f);
        }
        if (EffectFrames != null)
            Flash();
    }

    private void Flash()
    {
        var effect = new AnimatedSprite2D
        {
            SpriteFrames = EffectFrames,
            Animation = EffectAnimation,
            Scale = Vector2.One * EffectScale,
            Position = Swing.Position,
            FlipH = Fighter.Facing < 0f,
            Modulate = EffectColor,
            ZIndex = 3,
        };
        Fighter.AddChild(effect);
        effect.Play();
        var fade = effect.CreateTween();
        fade.TweenInterval(SwingTime);
        fade.TweenProperty(effect, "modulate:a", 0f, 0.15f);
        fade.TweenCallback(Callable.From(effect.QueueFree));
    }

    /// <summary>되돌려 베는 차례인지.</summary>
    private bool Returning => _done % 2 == 1 && !ReturnWarnPose.IsEmpty;

    public override void Cancel()
    {
        Swing.Live = false;
        Fighter.Relax();
    }
}
