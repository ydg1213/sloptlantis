using Godot;

namespace Fisola;

/// <summary>공격을 강하게 하거나 기를 빨리 모으게 한다.</summary>
public partial class AttackCharm : Charm
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public int BonusDamage;
    [Export] public int BonusHeavyDamage;
    [Export] public int BonusWaterDamage;
    /// <summary>기를 모으는 시간에 곱하는 값.</summary>
    [Export] public float ChargeTimeScale = 1f;

    protected override void OnEquipped()
    {
        Attack.BonusDamage += BonusDamage;
        Attack.BonusHeavyDamage += BonusHeavyDamage;
        Attack.BonusWaterDamage += BonusWaterDamage;
        Attack.ChargeTime *= ChargeTimeScale;
    }

    protected override void OnUnequipped()
    {
        Attack.BonusDamage -= BonusDamage;
        Attack.BonusHeavyDamage -= BonusHeavyDamage;
        Attack.BonusWaterDamage -= BonusWaterDamage;
        Attack.ChargeTime /= ChargeTimeScale;
    }
}
