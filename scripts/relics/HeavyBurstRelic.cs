using Godot;

namespace Fisola;

/// <summary>강공격이 맞은 자리가 깨지며 둘레의 적까지 다치게 한다.</summary>
public partial class HeavyBurstRelic : Charm
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public int Damage = 2;
    [Export] public float Radius = 48f;
    /// <summary>한 번 휘둘러 여럿이 맞아도 이 시간 안에는 한 번만 터진다(초).</summary>
    [Export] public float Pause = 0.35f;
    [Export] public Color Color = Colors.White;

    private float _wait;

    public override void _PhysicsProcess(double delta) => _wait = Mathf.Max(0f, _wait - (float)delta);

    protected override void OnEquipped() => Attack.Hit += OnHit;

    protected override void OnUnequipped() => Attack.Hit -= OnHit;

    private void OnHit(AttackHit hit)
    {
        if (!hit.Heavy || _wait > 0f)
            return;
        _wait = Pause;
        var at = hit.Target.GlobalPosition;
        Blast.Strike(Attack.Body, at, Radius, Damage);
        EffectArt.Leave(Attack.Body, "burst_body", at, Color, 1.4f);
        EffectArt.Leave(Attack.Body, "ring_body", at, Color, Radius / 84f);
    }
}
