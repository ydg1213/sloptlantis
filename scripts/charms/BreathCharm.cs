using Godot;

namespace Fisola;

/// <summary>공격을 맞힐 때마다 숨을 조금 되찾는다.</summary>
public partial class BreathCharm : Charm
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public BreathComponent Breath { get; set; }
    [Export] public float SecondsPerHit = 1f;

    protected override void OnEquipped() => Attack.Struck += OnStruck;

    protected override void OnUnequipped() => Attack.Struck -= OnStruck;

    private void OnStruck() => Breath.Refill(SecondsPerHit);
}
