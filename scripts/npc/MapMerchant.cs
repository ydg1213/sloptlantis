using Godot;

namespace Fisola;

/// <summary>
/// 자기가 서 있는 구역의 지도를 파는 상인. 탐험도가 RequiredPercent를 넘어야 팔고,
/// 살 수 있을 때 말을 걸면 값을 말한 뒤 한 번 더 말을 걸면 판다.
/// 지도를 사기 전에는 탐험도가 비밀이라 숫자 대신 말로 알려 준다.
/// </summary>
public partial class MapMerchant : Npc
{
    [Export] public float RequiredPercent = 40f;
    [Export] public int Price = 30;

    private bool _offered;

    protected override void OnVisitorChanged() => _offered = false;

    protected override string NextLine()
    {
        var zone = (GetTree().GetFirstNodeInGroup(Groups.Atlas) as IAtlas)?.ZoneAt(GlobalPosition);
        if (zone == null || zone.HasMap)
            return base.NextLine();

        if (zone.Percent < RequiredPercent)
        {
            float progress = zone.Percent / RequiredPercent;
            return progress < 0.4f ? "지도?\n안 돌아다닌 녀석한텐 안 팔아."
                : progress < 0.8f ? "좀 돌아다녔네.\n그래도 아직이야. 더 보고 와."
                : "거의 다 됐어.\n조금만 더 돌아보고 와.";
        }

        if (!_offered)
        {
            _offered = true;
            return $"이만하면 됐네. 조개 {Price}개야.\n살 거면 한 번 더 말 걸어.";
        }
        if (Visitor is not IShopper shopper || !shopper.TrySpendShells(Price))
            return $"조개가 모자라. {Price}개 가져와.";

        zone.GrantMap();
        GetTree().CallGroup(Groups.Notices, nameof(INoticeBoard.ShowNotice), $"{zone.Area.DisplayName} 지도",
            $"{KeyBindings.LabelOf(InputSetup.Map)} 키로 지도를 볼 수 있다. 세이브 포인트에서는 다른 세이브 포인트로 갈 수 있다.");
        return "자, 가져가.\n세이브 포인트에서 펴 봐.";
    }
}
