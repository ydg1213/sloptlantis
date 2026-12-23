using Godot;

namespace Fisola;

/// <summary>켜져 있는 동안 닿은 플레이어를 때리는 사각형. 노드 위치가 가운데다.</summary>
public partial class StrikeZone : Area2D
{
    /// <summary>반 칸 단위 피해량.</summary>
    [Export] public int Damage = 1;
    [Export] public Vector2 Size { get => _shape.Size; set => _shape.Size = value; }
    [Export] public bool Live;

    private readonly RectangleShape2D _shape = new();

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = PhysicsLayers.Player;
        AddChild(new CollisionShape2D { Shape = _shape });
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Live)
            return;
        foreach (var body in GetOverlappingBodies())
            (body as IDamageable)?.TakeDamage(Damage, GlobalPosition);
    }
}
