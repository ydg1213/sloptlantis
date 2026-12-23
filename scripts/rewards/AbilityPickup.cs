using Godot;

namespace Fisola;

/// <summary>능력 구슬. AbilityName은 플레이어의 Abilities 아래에 있는 노드 이름과 같아야 한다.</summary>
public partial class AbilityPickup : Pickup
{
    [Export] public StringName AbilityName = "";

    protected override bool Give(ICollector collector)
    {
        if (collector.FindAbility(AbilityName))
        {
            Description += $"\n{{{InputSetup.Skills}}} 키로 스킬을 열어 스킬포인트로 해금한다.";
            return true;
        }
        GD.PushWarning($"능력 {AbilityName}을(를) 찾지 못했습니다.");
        return false;
    }
}
