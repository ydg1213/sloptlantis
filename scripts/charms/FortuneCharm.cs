using Godot;

namespace Fisola;

/// <summary>조개를 몇 개 주울 때마다 하나를 더 얻는다.</summary>
public partial class FortuneCharm : Charm
{
    [Export] public InventoryComponent Inventory { get; set; }
    [Export] public int ShellsPerBonus = 3;

    protected override void OnEquipped() => Inventory.ShellsPerBonus = ShellsPerBonus;

    protected override void OnUnequipped() => Inventory.ShellsPerBonus = 0;
}
