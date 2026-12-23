using Godot;

namespace Fisola;

/// <summary>공격을 몇 번 맞힐 때마다 조개를 하나 얻는다.</summary>
public partial class ShellStrikeCharm : Charm
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public InventoryComponent Inventory { get; set; }
    [Export] public int HitsPerShell = 6;

    private int _hits;

    protected override void OnEquipped() => Attack.Struck += OnStruck;

    protected override void OnUnequipped() => Attack.Struck -= OnStruck;

    private void OnStruck()
    {
        if (++_hits % HitsPerShell == 0)
            Inventory.AddShells(1);
    }
}
