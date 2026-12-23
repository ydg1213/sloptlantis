using Godot;

namespace Fisola;

/// <summary>물방울 탄을 더 세고 빠르게 쏜다.</summary>
public partial class ShotCharm : Charm
{
    [Export] public WaterShotAbility Shot { get; set; }
    [Export] public int BonusDamage = 1;
    [Export] public float CooldownScale = 0.6f;

    protected override void OnEquipped()
    {
        Shot.Damage += BonusDamage;
        Shot.Cooldown *= CooldownScale;
    }

    protected override void OnUnequipped()
    {
        Shot.Damage -= BonusDamage;
        Shot.Cooldown /= CooldownScale;
    }
}
