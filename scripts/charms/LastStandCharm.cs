using Godot;

namespace Fisola;

/// <summary>체력이 얼마 남지 않은 동안 공격이 강해진다.</summary>
public partial class LastStandCharm : ConditionalAttackCharm
{
    [Export] public HealthComponent Health { get; set; }
    /// <summary>반 칸 단위. 체력이 이만큼이거나 그보다 적으면 강해진다.</summary>
    [Export] public int Threshold = 2;

    protected override bool Active => Health.Current <= Threshold;
}
