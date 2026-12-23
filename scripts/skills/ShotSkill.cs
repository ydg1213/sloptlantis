using Godot;

namespace Fisola;

/// <summary>물방울 탄을 조금 더 세거나 빠르게 쏜다.</summary>
public partial class ShotSkill : Skill
{
    [Export] public WaterShotAbility Shot { get; set; }
    [Export] public float Damage;
    [Export] public float Speed;

    protected override void Grant() => Apply(1f);

    protected override void Revoke() => Apply(-1f);

    private void Apply(float sign)
    {
        Shot.DamageRate += Damage * sign;
        Shot.FireRate += Speed * sign;
    }
}
