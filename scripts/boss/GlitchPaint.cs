using Godot;

namespace Fisola;

/// <summary>글리치 그림을 노드에 붙이고 깨진 조각을 흩뿌리는 도우미.</summary>
public static class GlitchPaint
{
    /// <summary>조각 그림 한 장에 나란히 든 모양의 수.</summary>
    private const int GrainKinds = 4;

    /// <summary>art의 동작 하나를 owner에 붙여 재생한다. duration을 주면 그 시간에 딱 맞게 재생한다(초).</summary>
    public static AnimatedSprite2D Play(Node2D owner, SpriteFrames art, StringName animation, float duration = 0f)
    {
        var sprite = new AnimatedSprite2D { SpriteFrames = art };
        owner.AddChild(sprite);
        float speed = duration > 0f ? (float)(art.GetFrameCount(animation) / art.GetAnimationSpeed(animation)) / duration : 1f;
        sprite.Play(animation, speed);
        return sprite;
    }

    /// <summary>깨진 화면 조각이 한 번 튀고 사라진다.</summary>
    public static void Burst(Node2D owner, Texture2D grains, Vector2 at, Vector2 direction, int amount, float speed, float gravity = 0f, float spread = 180f)
    {
        var particles = new CpuParticles2D
        {
            Texture = grains,
            Material = new CanvasItemMaterial { ParticlesAnimation = true, ParticlesAnimHFrames = GrainKinds, ParticlesAnimVFrames = 1 },
            AnimOffsetMin = 0f,
            AnimOffsetMax = 1f,
            Amount = amount,
            Lifetime = 0.55,
            OneShot = true,
            Explosiveness = 0.85f,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 10f,
            Direction = direction,
            Spread = spread,
            InitialVelocityMin = speed * 0.4f,
            InitialVelocityMax = speed * 1.3f,
            Gravity = new Vector2(0f, gravity),
            TopLevel = true,
            Position = at,
            ZIndex = 5,
            Emitting = true,
        };
        particles.Finished += particles.QueueFree;
        owner.AddChild(particles);
    }
}
