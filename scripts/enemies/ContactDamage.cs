using Godot;

namespace Fisola;

/// <summary>몸에 닿은 플레이어에게 피해를 준다. 붙어 있으면 무적이 끝날 때마다 다시 들어간다.</summary>
public partial class ContactDamage : Area2D
{
    /// <summary>반 칸 단위 피해량.</summary>
    [Export] public int Damage = 1;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = PhysicsLayers.Player;
    }

    public override void _PhysicsProcess(double delta)
    {
        foreach (var body in GetOverlappingBodies())
            (body as IDamageable)?.TakeDamage(Damage, GlobalPosition);
    }
}
