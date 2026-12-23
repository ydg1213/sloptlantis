using Godot;

namespace Fisola;

/// <summary>
/// 무적 동안 대상 그림을 반투명으로 깜빡인다. 색(RGB)은 건드리지 않고 투명도만 바꾼다.
/// </summary>
public partial class DamageBlink : Node
{
    [Export] public HealthComponent Health { get; set; }
    [Export] public CanvasItem Target { get; set; }
    [Export] public float Interval = 0.08f;
    [Export] public float FadedAlpha = 0.35f;

    public override void _Process(double delta)
    {
        if (Health == null || Target == null)
            return;

        bool faded = Health.IsInvincible && Mathf.PosMod(Health.InvincibleRemaining, Interval * 2f) < Interval;
        var color = Target.Modulate;
        color.A = faded ? FadedAlpha : 1f;
        Target.Modulate = color;
    }
}
