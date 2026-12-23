using Godot;

namespace Fisola;

/// <summary>숨이 얼마 남지 않은 동안 공격이 강해진다.</summary>
public partial class LowBreathCharm : ConditionalAttackCharm
{
    [Export] public BreathComponent Breath { get; set; }
    [Export] public float Threshold = 0.3f;

    protected override bool Active => Breath.Ratio <= Threshold;
}
