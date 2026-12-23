using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>맞은 적에게 독이 퍼져 한동안 조금씩 다친다. 다시 맞히면 시간이 새로 시작된다.</summary>
public partial class VenomRelic : Charm
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public int DamagePerTick = 1;
    [Export] public float Interval = 1f;
    [Export] public int Ticks = 3;
    [Export] public Color Color = new(0.6f, 0.95f, 0.45f);

    private sealed class Dose
    {
        public Node2D Target;
        public int Left;
        public float Wait;
    }

    private readonly List<Dose> _doses = new();

    protected override void OnEquipped() => Attack.Hit += OnHit;

    protected override void OnUnequipped()
    {
        Attack.Hit -= OnHit;
        _doses.Clear();
    }

    public override void _PhysicsProcess(double delta)
    {
        for (int i = _doses.Count - 1; i >= 0; i--)
        {
            var dose = _doses[i];
            if (!IsInstanceValid(dose.Target) || dose.Target is not IAfflictable { IsDefeated: false } target)
            {
                _doses.RemoveAt(i);
                continue;
            }
            if ((dose.Wait -= (float)delta) > 0f)
                continue;
            dose.Wait = Interval;
            target.Afflict(DamagePerTick, dose.Target.GlobalPosition);
            Splash.Burst(Attack.Body, Vector2.Up, 8, 34f, Color, gravity: -30f, spread: 70f, at: dose.Target.GlobalPosition);
            if (--dose.Left <= 0)
                _doses.RemoveAt(i);
        }
    }

    private void OnHit(AttackHit hit)
    {
        if (!hit.Hurt || hit.Target is not IAfflictable)
            return;
        var dose = _doses.Find(one => one.Target == hit.Target);
        if (dose == null)
            _doses.Add(dose = new Dose { Target = hit.Target, Wait = Interval });
        dose.Left = Ticks;
    }
}
