using Godot;

namespace Fisola;

/// <summary>장신구. CharmName은 플레이어의 Charms 아래에 있는 노드 이름과 같아야 한다.</summary>
public partial class CharmPickup : Pickup
{
    [Export] public StringName CharmName = "";

    protected override bool Give(ICollector collector)
    {
        var charm = collector.AddCharm(CharmName);
        if (charm == null)
        {
            GD.PushWarning($"장신구 {CharmName}을(를) 찾지 못했습니다.");
            return false;
        }
        Title = charm.DisplayName;
        string slot = charm.Kind == CharmKind.Relic ? "보스 수집품 칸에 " : "";
        Description = $"{charm.Description}\n{{{InputSetup.Inventory}}} 키로 인벤토리를 열어 {slot}장착한다.";
        return true;
    }
}
