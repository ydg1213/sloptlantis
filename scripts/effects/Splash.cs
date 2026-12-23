using Godot;

namespace Fisola;

/// <summary>한 번 튀고 사라지는 알갱이(물보라, 거품, 먼지). 그림이 생기기 전까지 쓰는 간단한 효과다.</summary>
public static class Splash
{
    public static void Burst(Node2D owner, Vector2 direction, int amount, float speed, Color color, float below = 0f, float gravity = 0f, float spread = 40f, Vector2? at = null)
    {
        var particles = new CpuParticles2D
        {
            Amount = amount,
            Lifetime = 0.5,
            OneShot = true,
            Explosiveness = 0.75f,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 6f,
            Direction = direction,
            Spread = spread,
            InitialVelocityMin = speed * 0.5f,
            InitialVelocityMax = speed * 1.3f,
            Gravity = new Vector2(0f, gravity),
            ScaleAmountMin = 1.2f,
            ScaleAmountMax = 3f,
            Color = color,
            TopLevel = true,
            Position = (at ?? owner.GlobalPosition) + new Vector2(0f, below),
            ZIndex = 5,
            Emitting = true,
        };
        particles.Finished += particles.QueueFree;
        owner.AddChild(particles);
    }
}
