using Godot;

namespace Fisola;

/// <summary>최대 체력이나 맞은 뒤의 무적 시간을 조금 늘린다.</summary>
public partial class HealthSkill : Skill
{
    [Export] public HealthComponent Health { get; set; }
    /// <summary>반 칸 단위.</summary>
    [Export] public int Extra;
    [Export] public float GuardSeconds;

    protected override void Grant() => Apply(1);

    protected override void Revoke() => Apply(-1);

    private void Apply(int sign)
    {
        Health.ChangeMax(Extra * sign);
        Health.InvincibleTime += GuardSeconds * sign;
    }
}
