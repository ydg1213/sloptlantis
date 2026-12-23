using Godot;

namespace Fisola;

/// <summary>에코 소나의 음파가 적을 다치게 한다.</summary>
public partial class SonarCharm : Charm
{
    [Export] public SonarAbility Sonar { get; set; }
    [Export] public int Damage = 2;

    protected override void OnEquipped() => Sonar.Pinged += OnPinged;

    protected override void OnUnequipped() => Sonar.Pinged -= OnPinged;

    private void OnPinged(Vector2 center, float radius) => Blast.Strike(Sonar.Origin, center, radius, Damage);
}
