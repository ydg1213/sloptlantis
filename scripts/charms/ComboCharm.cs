using Godot;

namespace Fisola;

/// <summary>쉬지 않고 이어서 맞히는 동안 공격이 강해진다.</summary>
public partial class ComboCharm : ConditionalAttackCharm
{
    [Export] public int HitsNeeded = 3;
    /// <summary>이 시간 안에 다시 맞히지 못하면 끊긴다(초).</summary>
    [Export] public float Window = 1.6f;

    private int _hits;
    private float _remaining;

    protected override bool Active => _hits >= HitsNeeded;

    public override void _PhysicsProcess(double delta)
    {
        if (_remaining > 0f && (_remaining -= (float)delta) <= 0f)
            _hits = 0;
        base._PhysicsProcess(delta);
    }

    protected override void OnEquipped() => Attack.Struck += OnStruck;

    protected override void OnUnequipped()
    {
        Attack.Struck -= OnStruck;
        _hits = 0;
        base.OnUnequipped();
    }

    private void OnStruck()
    {
        _hits++;
        _remaining = Window;
    }
}
