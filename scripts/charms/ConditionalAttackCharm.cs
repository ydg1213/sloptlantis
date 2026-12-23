using Godot;

namespace Fisola;

/// <summary>조건이 맞는 동안에만 공격이 강해지는 장신구. 상속해서 Active만 정한다.</summary>
public abstract partial class ConditionalAttackCharm : Charm
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public int BonusDamage = 1;

    private bool _applied;

    protected abstract bool Active { get; }

    public override void _PhysicsProcess(double delta) => Apply(Equipped && Active);

    protected override void OnUnequipped() => Apply(false);

    private void Apply(bool on)
    {
        if (_applied == on)
            return;
        _applied = on;
        Attack.BonusDamage += on ? BonusDamage : -BonusDamage;
    }
}
