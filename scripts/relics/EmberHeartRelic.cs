using Godot;

namespace Fisola;

/// <summary>맞는 순간 불길이 터져 둘레의 적을 태운다.</summary>
public partial class EmberHeartRelic : Charm
{
    [Export] public Node2D Body { get; set; }
    [Export] public HealthComponent Health { get; set; }
    [Export] public int Damage = 3;
    [Export] public float Radius = 64f;
    [Export] public Color Color = new(1f, 0.55f, 0.25f);

    protected override void OnEquipped() => Health.Damaged += OnDamaged;

    protected override void OnUnequipped() => Health.Damaged -= OnDamaged;

    private void OnDamaged(int amount, Vector2 source)
    {
        var center = Body.GlobalPosition;
        // 충돌을 처리하는 도중일 수 있으므로 끝난 뒤에 찾는다.
        Callable.From(() => Blast.Strike(Body, center, Radius, Damage)).CallDeferred();
        EffectArt.Leave(Body, "ring_body", center, Color, Radius / 84f);
        Splash.Burst(Body, Vector2.Up, 26, 120f, Color, gravity: 40f, spread: 180f);
    }
}
