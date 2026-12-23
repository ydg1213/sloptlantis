using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 게임 장면에서 저장과 이어하기를 맡는다. 시작할 때 고른 세이브의 진행도를 돌려놓고,
/// 플레이어가 세이브 포인트를 작동시킬 때와 메뉴에서 저장을 고를 때 저장한다. 다른 노드들이 준비된 뒤에 움직이도록 장면의 마지막에 둔다.
/// </summary>
public partial class SaveKeeper : Node
{
    [Signal] public delegate void SavedEventHandler();

    private readonly ISaveStore _store = new FileSaveStore();
    private List<IProgressHolder> _holders;

    /// <summary>타이틀에서 고른 세이브로 하고 있는지. 장면을 에디터에서 바로 실행하면 false.</summary>
    public bool CanSave => GameSession.Current != null && _holders.Count > 0;

    public override void _Ready()
    {
        var save = GameSession.Current;
        _holders = GetTree().GetNodesInGroup(Groups.ProgressHolders).OfType<IProgressHolder>().ToList();
        if (save == null || _holders.Count == 0)
        {
            SetProcess(false);
            return;
        }

        foreach (var holder in _holders)
            holder.ReadProgress(save);
        foreach (var point in GetTree().GetNodesInGroup(Groups.SavePoints).OfType<SavePoint>())
        {
            point.Rested += () => Save();
            if (save.HasPosition && point.IsVisited && point.ArrivalPoint.DistanceTo(new Vector2(save.X, save.Y)) < 1f)
                point.SetActive(true);
        }
    }

    public override void _Process(double delta) => GameSession.Current.PlaySeconds += delta;

    /// <summary>지금 진행도를 적는다. 적지 못했으면 false.</summary>
    public bool Save()
    {
        if (!CanSave)
            return false;
        var save = GameSession.Current;
        foreach (var holder in _holders)
            holder.WriteProgress(save);
        save.Flags = GameSession.Flags.ToList();
        save.ZoneName = ZoneNameAt(new Vector2(save.X, save.Y));
        if (!_store.Write(save))
            return false;
        EmitSignal(SignalName.Saved);
        return true;
    }

    private string ZoneNameAt(Vector2 point) =>
        GetTree().GetNodesInGroup(Groups.Zones).OfType<ZoneArea>()
            .FirstOrDefault(zone => zone.Bounds.HasPoint(point))?.DisplayName ?? "";
}
