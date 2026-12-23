using Godot;

namespace Fisola;

/// <summary>맞은 뒤 무적 시간이 길어진다.</summary>
public partial class GuardCharm : Charm
{
    [Export] public HealthComponent Health { get; set; }
    [Export] public float ExtraTime = 0.5f;

    protected override void OnEquipped() => Health.InvincibleTime += ExtraTime;

    protected override void OnUnequipped() => Health.InvincibleTime -= ExtraTime;
}
