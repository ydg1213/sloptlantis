using Godot;

namespace Fisola;

/// <summary>조개 화폐.</summary>
public partial class ShellPickup : Pickup
{
    [Export] public int Amount = 1;

    public override void _Ready()
    {
        base._Ready();
        AddToGroup(Groups.Magnetic);
    }

    protected override bool Give(ICollector collector)
    {
        collector.AddShells(Amount);
        return true;
    }
}
