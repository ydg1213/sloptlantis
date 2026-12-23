using Godot;

namespace Fisola;

/// <summary>보스 공격에 함께 쓰는 이펙트 그림을 붙이는 도우미. 그림은 tools/make_boss_effects.py가 만든다.</summary>
public static class EffectArt
{
    /// <summary>그림 두 칸이 게임의 한 칸이다.</summary>
    public const float Scale = 0.5f;

    private const string Path = "res://scenes/boss/EffectFrames.tres";
    private static SpriteFrames _frames;

    public static SpriteFrames Frames => _frames ??= GD.Load<SpriteFrames>(Path);

    /// <summary>동작 하나를 owner에 붙여 재생한다. duration을 주면 그 시간에 딱 맞춘다(초).</summary>
    public static AnimatedSprite2D Play(Node2D owner, StringName animation, float duration = 0f)
    {
        var sprite = GlitchPaint.Play(owner, Frames, animation, duration);
        sprite.Scale = Vector2.One * Scale;
        return sprite;
    }

    /// <summary>맨 아랫줄이 바닥(노드 위치)에 살짝 묻히게 놓는다.</summary>
    public static AnimatedSprite2D Stand(AnimatedSprite2D sprite)
    {
        sprite.Position = new Vector2(0f, 1f - FrameSize(sprite.Animation).Y * sprite.Scale.Y / 2f);
        return sprite;
    }

    /// <summary>한 번 재생하고 사라지는 그림을 at(전역 좌표)에 남긴다. 충돌을 처리하는 도중에 불러도 된다.</summary>
    public static void Leave(Node2D near, StringName animation, Vector2 at, Color color, float size = 1f)
    {
        var parent = near.GetParent();
        var sprite = new AnimatedSprite2D { SpriteFrames = Frames, Animation = animation, Modulate = color, ZIndex = near.ZIndex, Scale = Vector2.One * Scale * size, Autoplay = animation };
        sprite.AnimationFinished += sprite.QueueFree;
        if (parent is CanvasItem canvas)
            sprite.Position = canvas.GetGlobalTransform().AffineInverse() * at;
        parent.CallDeferred(Node.MethodName.AddChild, sprite);
    }

    /// <summary>지금 보여 줄 장면. 이어 붙여 그릴 때 쓴다.</summary>
    public static Texture2D FrameAt(StringName animation, float time) =>
        Frames.GetFrameTexture(animation, Mathf.PosMod((int)(time * Frames.GetAnimationSpeed(animation)), Frames.GetFrameCount(animation)));

    public static Vector2 FrameSize(StringName animation) => Frames.GetFrameTexture(animation, 0).GetSize();
}
