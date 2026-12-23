using Godot;

namespace Fisola;

/// <summary>적을 쓰러뜨릴 때마다 공격이 세지고 숨이 트인다. 한동안 쓰러뜨리지 못하면 처음으로 돌아간다.</summary>
public partial class VengeanceRelic : Charm
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public BreathComponent Breath { get; set; }
    [Export] public int MaxStacks = 3;
    [Export] public float Seconds = 12f;
    [Export] public float BreathPerKill = 5f;
    [Export] public Color Color = new(0.55f, 0.75f, 1f);

    private int _stacks;
    private float _remaining;

    protected override void OnEquipped() => Attack.Hit += OnHit;

    protected override void OnUnequipped()
    {
        Attack.Hit -= OnHit;
        SetStacks(0);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_remaining > 0f && (_remaining -= (float)delta) <= 0f)
            SetStacks(0);
    }

    private void OnHit(AttackHit hit)
    {
        if (!hit.Hurt || hit.Target is not IAfflictable { IsDefeated: true })
            return;
        SetStacks(Mathf.Min(MaxStacks, _stacks + 1));
        _remaining = Seconds;
        Breath.Refill(BreathPerKill);
        EffectArt.Leave(Attack.Body, "ring_body", Attack.Body.GlobalPosition, Color, 0.3f + 0.15f * _stacks);
    }

    private void SetStacks(int stacks)
    {
        Attack.BonusDamage += stacks - _stacks;
        _stacks = stacks;
    }
}
