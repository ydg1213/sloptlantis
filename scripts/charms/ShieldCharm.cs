using Godot;

namespace Fisola;

/// <summary>한 번 맞는 것을 막아 준다. 막고 나면 시간이 지나야 다시 준비된다.</summary>
public partial class ShieldCharm : Charm
{
    [Export] public HealthComponent Health { get; set; }
    [Export] public float RechargeSeconds = 25f;

    private float _wait;

    protected override void OnEquipped()
    {
        _wait = RechargeSeconds;
        Health.ShieldBroken += OnBroken;
    }

    protected override void OnUnequipped()
    {
        Health.ShieldBroken -= OnBroken;
        Health.Shielded = false;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Equipped || Health.Shielded || (_wait -= (float)delta) > 0f)
            return;
        Health.Shielded = true;
    }

    private void OnBroken() => _wait = RechargeSeconds;
}
