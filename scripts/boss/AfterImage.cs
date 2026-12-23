using Godot;

namespace Fisola;

/// <summary>빠르게 움직인 자리에 남아 옅어지는 푸른 그림자.</summary>
public partial class AfterImage : Sprite2D
{
    private const float FadeTime = 0.22f;

    /// <summary>model이 지금 보여 주는 장면을 같은 자리에 남긴다.</summary>
    public static AfterImage Of(AnimatedSprite2D model)
    {
        var image = new AfterImage
        {
            Texture = model.SpriteFrames.GetFrameTexture(model.Animation, model.Frame),
            TopLevel = true,
            GlobalTransform = model.GlobalTransform,
            Offset = model.Offset,
            FlipH = model.FlipH,
            Modulate = new Color(0.35f, 0.75f, 1.6f, 0.5f),
            ZIndex = 1,
        };
        model.GetParent().AddChild(image);
        return image;
    }

    public override void _Ready()
    {
        ResetPhysicsInterpolation();
        var fade = CreateTween();
        fade.TweenProperty(this, "modulate:a", 0f, FadeTime);
        fade.TweenCallback(Callable.From(QueueFree));
    }
}
