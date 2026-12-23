using Godot;

namespace Fisola;

/// <summary>체력이 가득한 동안 휘두를 때마다 뿔 모양 파동이 앞으로 날아간다.</summary>
public partial class LanceWaveRelic : Charm
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public HealthComponent Health { get; set; }
    [Export] public int Damage = 1;
    [Export] public int HeavyDamage = 2;
    [Export] public Texture2D Texture { get; set; }

    protected override void OnEquipped() => Attack.Swung += OnSwung;

    protected override void OnUnequipped() => Attack.Swung -= OnSwung;

    private void OnSwung(Vector2 aim, bool heavy)
    {
        if (Health.Current < Health.Max)
            return;
        var body = Attack.Body;
        body.GetParent().AddChild(new LanceWave
        {
            Direction = aim, Damage = heavy ? HeavyDamage : Damage, Texture = Texture, Position = body.Position + aim * 22f,
        });
    }
}
