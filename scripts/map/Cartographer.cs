using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 모든 구역의 탐험 기록을 만들고, 화면에 들어온 구간을 계속 적는다. 구역 장면들이 준비된 뒤에 움직이도록 구역보다 아래에 둔다.
/// </summary>
public partial class Cartographer : Node, IAtlas, IProgressHolder
{
    [Export] public ExplorationRules Rules { get; set; }
    /// <summary>몇 물리 프레임마다 화면을 확인할지.</summary>
    [Export] public int Interval = 6;

    private readonly List<ZoneSurvey> _zones = new();
    private int _frame;

    public IReadOnlyList<ZoneSurvey> Zones => _zones;

    public override void _Ready()
    {
        AddToGroup(Groups.Atlas);
        AddToGroup(Groups.ProgressHolders);
        foreach (var area in InGroup<ZoneArea>(Groups.Zones))
            _zones.Add(CreateSurvey(area));
    }

    public override void _PhysicsProcess(double delta)
    {
        if (++_frame % Interval != 0 || GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
            return;
        var viewport = GetViewport();
        var view = viewport.GetCanvasTransform().AffineInverse() * viewport.GetVisibleRect();
        // 다른 구역으로 막 옮겨졌다면 카메라가 아직 옛 자리에 있을 수 있다.
        if (view.HasPoint(player.GlobalPosition))
            ZoneAt(player.GlobalPosition)?.MarkSeen(view);
    }

    public ZoneSurvey ZoneAt(Vector2 globalPosition) =>
        _zones.FirstOrDefault(zone => zone.Area.Bounds.HasPoint(globalPosition));

    public void WriteProgress(SaveData data)
    {
        data.SeenCells.Clear();
        foreach (var zone in _zones)
            data.SeenCells[zone.Id] = zone.WriteSeen();
    }

    public void ReadProgress(SaveData data)
    {
        foreach (var zone in _zones)
        {
            if (data.SeenCells.TryGetValue(zone.Id, out string seen))
                zone.ReadSeen(seen);
        }
    }

    private ZoneSurvey CreateSurvey(ZoneArea area)
    {
        bool Inside(Node2D node) => area.Bounds.HasPoint(node.GlobalPosition);
        var savePoints = InGroup<SavePoint>(Groups.SavePoints).Where(Inside).ToList();
        // 이미 주운 것도 이 프레임까지는 장면에 남아 있어서 전체 개수를 셀 수 있다.
        var collectibles = InGroup<Pickup>(Groups.Collectibles).Where(Inside)
            .Select(item => new Collectible(GameSession.FlagFor(item), item.Category, item.GlobalPosition)).ToList();
        var terrain = new ZoneTerrain(area,
            savePoints.Select(point => point.ArrivalPoint),
            InGroup<HiddenPassage>(Groups.EchoRevealable).Where(Inside).Select(passage => passage.EchoBounds));
        return new ZoneSurvey(area, terrain, Rules, collectibles,
            InGroup<BossRoom>(Groups.BossRooms).Where(Inside).ToList(), savePoints);
    }

    private IEnumerable<T> InGroup<T>(StringName group) => GetTree().GetNodesInGroup(group).OfType<T>();
}
