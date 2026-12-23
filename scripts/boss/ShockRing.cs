using Godot;

namespace Fisola;

/// <summary>한 점에서 퍼져 나가며 사라지는 빛의 고리.</summary>
public partial class ShockRing : Node2D, IResettable
{
    public Color Color { get; set; } = Colors.White;
    public float Radius { get; set; } = 170f;
    public float Duration { get; set; } = 0.55f;

    /// <summary>그림의 고리가 끝까지 퍼졌을 때의 반지름.</summary>
    private const float ArtRadius = 168f;

    public override void _Ready()
    {
        ZIndex = 5;
        AddToGroup(Groups.Resettable);
        var sprite = EffectArt.Play(this, "ring_body", Duration);
        sprite.Scale = Vector2.One * Radius / ArtRadius;
        sprite.Modulate = Color.Lightened(0.15f);
        sprite.AnimationFinished += QueueFree;
    }

    public void ResetState() => QueueFree();
}
