using Godot;

namespace Fisola;

/// <summary>가만히 있으면 체력을 천천히 되찾는다.</summary>
public partial class RestingCharm : StillnessCharm
{
    [Export] public HealthComponent Health { get; set; }
    /// <summary>반 칸 단위 회복량.</summary>
    [Export] public int HealAmount = 1;

    protected override void OnStill() => Health.Heal(HealAmount);
}
