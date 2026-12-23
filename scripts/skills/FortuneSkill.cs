using Godot;

namespace Fisola;

/// <summary>조개를 조금 더 얻는다.</summary>
public partial class FortuneSkill : Skill
{
    [Export] public InventoryComponent Inventory { get; set; }
    [Export] public float Rate = 0.05f;

    protected override void Grant() => Inventory.BonusRate += Rate;

    protected override void Revoke() => Inventory.BonusRate -= Rate;
}
