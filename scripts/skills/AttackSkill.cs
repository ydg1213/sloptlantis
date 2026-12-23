using Godot;

namespace Fisola;

/// <summary>공격 피해나 기를 모으는 빠르기를 조금 올린다. 비율은 0.06이면 6%다.</summary>
public partial class AttackSkill : Skill
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public float Land;
    [Export] public float Water;
    [Export] public float Heavy;
    [Export] public float ChargeSpeed;

    protected override void Grant() => Apply(1f);

    protected override void Revoke() => Apply(-1f);

    private void Apply(float sign)
    {
        Attack.LandRate += Land * sign;
        Attack.WaterRate += Water * sign;
        Attack.HeavyRate += Heavy * sign;
        Attack.ChargeRate += ChargeSpeed * sign;
    }
}
