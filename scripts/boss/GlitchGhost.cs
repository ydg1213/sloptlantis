using Godot;

namespace Fisola;

/// <summary>보스 몸에 꼭 맞춰 겹치는 글리치 장면. 뿔이 돋거나, 몸이 깨져 사라지고 다시 모이는 모습에 쓴다.</summary>
public partial class GlitchGhost : Node2D, IResettable
{
    private SpriteFrames _art;
    private StringName _animation;
    private AnimatedSprite2D _model;
    private float _duration;
    private bool _flip;

    /// <summary>model과 같은 자리, 크기, 방향으로 그린다. 장면은 duration 동안 한 번 재생된다.</summary>
    public static GlitchGhost Of(AnimatedSprite2D model, bool flip, SpriteFrames art, StringName animation, float duration) =>
        new() { _model = model, _flip = flip, _art = art, _animation = animation, _duration = duration };

    public override void _Ready()
    {
        ZIndex = 6;
        AddToGroup(Groups.Resettable);
        var sprite = GlitchPaint.Play(this, _art, _animation, _duration);
        sprite.Position = _model.Position;
        sprite.Offset = _model.Offset;
        sprite.Scale = new Vector2(_model.Scale.Y, _model.Scale.Y);
        sprite.FlipH = _flip;
        sprite.AnimationFinished += QueueFree;
    }

    public void ResetState() => QueueFree();
}
