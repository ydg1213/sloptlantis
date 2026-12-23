using Godot;

namespace Fisola;

/// <summary>육중한 곰. 체력이 절반이 되면 포효하며 글리치 뿔이 자라나고, 그 뒤로 기술이 세진다.</summary>
public partial class BearPhase : DuelPhase
{
    [Export] public SpriteFrames CalmFrames { get; set; }
    [Export] public SpriteFrames HornedFrames { get; set; }
    [Export] public StringName RoarPose = "roar";
    [Export] public float TransformTime = 1.7f;
    /// <summary>뿔이 돋는 순간. TransformTime보다 짧아야 한다.</summary>
    [Export] public float HornTime = 0.9f;
    [Export] public SpriteFrames GlitchArt { get; set; }
    [Export] public StringName HornAnimation = "horns";
    [Export] public Texture2D Grains { get; set; }

    private Tween _growing;

    public override void Restart()
    {
        base.Restart();
        _growing?.Kill();
        Fighter.Wear(CalmFrames);
    }

    protected override float Enrage()
    {
        // 하던 기술이 정리된 뒤에 자세를 잡도록 한 박자 늦춘다.
        _growing = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        _growing.TweenInterval(0.05f);
        _growing.TweenCallback(Callable.From(Roar));
        _growing.TweenInterval(HornTime);
        _growing.TweenCallback(Callable.From(GrowHorns));
        return TransformTime;
    }

    private void Roar()
    {
        Fighter.Relax();
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Pose = RoarPose;
        Stage.Place(GlitchGhost.Of(Fighter.Sprite, Fighter.Facing < 0f, GlitchArt, HornAnimation, HornTime), Fighter.GlobalPosition);
    }

    private void GrowHorns()
    {
        Fighter.Wear(HornedFrames);
        GlitchPaint.Burst(Fighter, Grains, Fighter.GlobalPosition + new Vector2(Fighter.Facing * 8f, -Fighter.HalfHeight - 14f), Vector2.Up, 36, 150f, 60f);
        _growing = CreateTween();
        _growing.TweenInterval(TransformTime - HornTime - 0.1f);
        _growing.TweenCallback(Callable.From(Fighter.Relax));
    }
}
