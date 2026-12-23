using Godot;

namespace Fisola;

/// <summary>새 능력. AbilityName은 플레이어의 Abilities 아래에 있는 노드 이름과 같아야 한다.</summary>
public partial class AbilityPickup : Pickup
{
    [Export] public StringName AbilityName = "";

    protected override bool Give(ICollector collector)
    {
        if (collector.UnlockAbility(AbilityName))
            return true;
        GD.PushWarning($"능력 {AbilityName}을(를) 찾지 못했습니다.");
        return false;
    }
}
