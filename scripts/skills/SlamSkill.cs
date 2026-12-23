using Godot;

namespace Fisola;

/// <summary>꼬리 내려찍기가 조금 더 세진다.</summary>
public partial class SlamSkill : Skill
{
    [Export] public TailSlamAbility Slam { get; set; }
    [Export] public float Damage = 0.1f;

    protected override void Grant() => Slam.DamageRate += Damage;

    protected override void Revoke() => Slam.DamageRate -= Damage;
}
