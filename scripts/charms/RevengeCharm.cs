using Godot;

namespace Fisola;

/// <summary>맞은 뒤 얼마 동안 공격이 강해진다.</summary>
public partial class RevengeCharm : ConditionalAttackCharm
{
    [Export] public HealthComponent Health { get; set; }
    [Export] public float Seconds = 5f;

    private float _remaining;

    protected override bool Active => _remaining > 0f;

    public override void _PhysicsProcess(double delta)
    {
        _remaining = Mathf.Max(0f, _remaining - (float)delta);
        base._PhysicsProcess(delta);
    }

    protected override void OnEquipped() => Health.Damaged += OnDamaged;

    protected override void OnUnequipped()
    {
        Health.Damaged -= OnDamaged;
        _remaining = 0f;
        base.OnUnequipped();
    }

    private void OnDamaged(int amount, Vector2 source) => _remaining = Seconds;
}
