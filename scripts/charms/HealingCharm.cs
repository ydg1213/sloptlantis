using Godot;

namespace Fisola;

/// <summary>공격을 몇 번 맞힐 때마다 체력을 조금 되찾는다.</summary>
public partial class HealingCharm : Charm
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public HealthComponent Health { get; set; }
    [Export] public int HitsPerHeal = 8;
    /// <summary>반 칸 단위 회복량.</summary>
    [Export] public int HealAmount = 1;

    private int _hits;

    protected override void OnEquipped() => Attack.Struck += OnStruck;

    protected override void OnUnequipped() => Attack.Struck -= OnStruck;

    private void OnStruck()
    {
        if (++_hits % HitsPerHeal == 0)
            Health.Heal(HealAmount);
    }
}
