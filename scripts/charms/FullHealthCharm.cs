using Godot;

namespace Fisola;

/// <summary>체력이 가득한 동안 공격이 강해진다.</summary>
public partial class FullHealthCharm : ConditionalAttackCharm
{
    [Export] public HealthComponent Health { get; set; }

    protected override bool Active => Health.Current >= Health.Max;
}
