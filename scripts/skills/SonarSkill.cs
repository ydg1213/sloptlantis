using Godot;

namespace Fisola;

/// <summary>에코 소나를 조금 더 자주 쏜다.</summary>
public partial class SonarSkill : Skill
{
    [Export] public SonarAbility Sonar { get; set; }
    [Export] public float Speed = 0.1f;

    protected override void Grant() => Sonar.FireRate += Speed;

    protected override void Revoke() => Sonar.FireRate -= Speed;
}
