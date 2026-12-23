using Godot;

namespace Fisola;

/// <summary>특수능력을 여는 노드. 능력 구슬을 먼저 얻어야 찍을 수 있다.</summary>
public partial class AbilitySkill : Skill
{
    [Export] public Ability Ability { get; set; }

    public override bool IsMain => true;
    public override string Missing => Ability.Found ? "" : "아직 이 능력의 구슬을 얻지 못했다.";

    protected override void Grant() => Ability.Unlocked = true;

    protected override void Revoke()
    {
        Ability.Interrupt();
        Ability.Unlocked = false;
    }
}
