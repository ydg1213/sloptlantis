using Godot;

namespace Fisola;

/// <summary>영혼을 불태우는 푸른 불길. Burning을 켜면 몸을 감싸고 타오른다.</summary>
public partial class SoulFlame : CpuParticles2D
{
    [Export] public Vector2 Body = new(9f, 24f);

    public bool Burning
    {
        get => Emitting;
        set => Emitting = value;
    }

    public override void _Ready()
    {
        Emitting = false;
        Amount = 34;
        Lifetime = 0.6;
        LocalCoords = false;
        EmissionShape = EmissionShapeEnum.Rectangle;
        EmissionRectExtents = Body;
        Direction = Vector2.Up;
        Spread = 14f;
        Gravity = new Vector2(0f, -110f);
        InitialVelocityMin = 12f;
        InitialVelocityMax = 46f;
        Texture = GD.Load<Texture2D>("res://assets/sprites/boss/soul_wisp.png");
        Material = new CanvasItemMaterial { ParticlesAnimation = true, ParticlesAnimHFrames = 5, ParticlesAnimVFrames = 1 };
        AnimSpeedMin = 1f;
        AnimSpeedMax = 1f;
        ScaleAmountMin = 0.25f;
        ScaleAmountMax = 0.5f;
        var size = new Curve();
        size.AddPoint(new Vector2(0f, 0.5f));
        size.AddPoint(new Vector2(0.25f, 1f));
        size.AddPoint(new Vector2(1f, 0.1f));
        ScaleAmountCurve = size;
        ColorRamp = new Gradient
        {
            Offsets = new[] { 0f, 0.3f, 0.7f, 1f },
            Colors = new[] { new Color(1f, 1f, 1f), new Color(0.85f, 0.95f, 1f), new Color(0.6f, 0.6f, 1f, 0.9f), new Color(0.5f, 0.35f, 1f, 0f) },
        };
    }

    /// <summary>한 번 크게 솟구친다.</summary>
    public static void Flare(Node2D owner, Vector2 at) =>
        Splash.Burst(owner, Vector2.Up, 60, 210f, new Color(0.45f, 0.85f, 1f), 0f, -60f, 70f, at);
}
