using Godot;

namespace Fisola;

/// <summary>가까운 조개를 끌어당긴다.</summary>
public partial class MagnetCharm : Charm
{
    [Export] public Node2D Center { get; set; }
    [Export] public float Radius = 72f;
    [Export] public float PullSpeed = 260f;

    public override void _PhysicsProcess(double delta)
    {
        if (!Equipped)
            return;
        foreach (var node in GetTree().GetNodesInGroup(Groups.Magnetic))
        {
            if (node is Node2D item && item.GlobalPosition.DistanceTo(Center.GlobalPosition) <= Radius)
                item.GlobalPosition = item.GlobalPosition.MoveToward(Center.GlobalPosition, PullSpeed * (float)delta);
        }
    }
}
