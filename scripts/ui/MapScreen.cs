using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// M키로 여닫는 지도 화면. 열려 있는 동안 게임이 멈춘다. 지도가 없는 구역은 구조도 탐험도도 보여 주지 않는다.
/// 세이브 포인트에 서서 열면, 지도를 가진 구역의 켜 둔 세이브 포인트로 이동할 수 있다.
/// </summary>
public partial class MapScreen : PausingScreen
{
    [Export] public float FadeTime = 0.2f;

    private MapView _view;
    private Label _title;
    private Label _locked;
    private Label _progress;
    private Label _items;
    private Label _charms;
    private Label _hint;

    private IAtlas _atlas;
    private int _index;
    private ZoneSurvey _here;
    private SavePoint _standing;
    private List<SavePoint> _targets = new();
    private int _target = -1;
    private bool _traveling;

    private ZoneSurvey Shown => _atlas.Zones[_index];
    private bool CanTravelFromHere => _standing != null && _here is { HasMap: true };

    public override void _Ready()
    {
        base._Ready();
        _view = GetNode<MapView>("Page/View");
        _title = GetNode<Label>("Page/Title");
        _locked = GetNode<Label>("Page/Locked");
        _progress = GetNode<Label>("Page/Progress");
        _items = GetNode<Label>("Page/Items");
        _charms = GetNode<Label>("Page/Charms");
        _hint = GetNode<Label>("Page/Hint");
        GetNode<Button>("Page/Previous").Pressed += () => ChangeZone(-1);
        GetNode<Button>("Page/Next").Pressed += () => ChangeZone(1);
        _view.SavePointClicked += OnSavePointClicked;
    }

    public override void _Input(InputEvent @event)
    {
        if (_traveling || @event.IsEcho())
            return;
        if (@event.IsActionPressed(InputSetup.Map))
        {
            if (Visible)
                Close();
            else
                Open();
        }
        else if (!Visible)
            return;
        else if (@event.IsActionPressed("ui_cancel"))
            Close();
        else if (@event.IsActionPressed(InputSetup.MoveLeft))
            ChangeZone(-1);
        else if (@event.IsActionPressed(InputSetup.MoveRight))
            ChangeZone(1);
        else if (@event.IsActionPressed(InputSetup.MoveUp))
            ChangeTarget(-1);
        else if (@event.IsActionPressed(InputSetup.MoveDown))
            ChangeTarget(1);
        else if (@event.IsActionPressed(InputSetup.Jump) || @event.IsActionPressed("ui_accept"))
            Travel();
        else
            return;
        GetViewport().SetInputAsHandled();
    }

    private void Open()
    {
        _atlas = GetTree().GetFirstNodeInGroup(Groups.Atlas) as IAtlas;
        if (_atlas == null || _atlas.Zones.Count == 0
            || GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player || !TryOpen())
            return;

        _here = _atlas.ZoneAt(player.GlobalPosition);
        _standing = _atlas.Zones.SelectMany(zone => zone.SavePoints).FirstOrDefault(point => point.IsOccupied && point.IsVisited);
        _index = _here == null ? 0 : _atlas.Zones.ToList().IndexOf(_here);
        Refresh();
    }

    private void ChangeZone(int step)
    {
        _index = Mathf.PosMod(_index + step, _atlas.Zones.Count);
        Refresh();
    }

    private void ChangeTarget(int step)
    {
        if (_targets.Count == 0)
            return;
        _target = _target < 0 ? 0 : Mathf.PosMod(_target + step, _targets.Count);
        _view.Select(_targets[_target]);
    }

    private void OnSavePointClicked(SavePoint point)
    {
        int clicked = _targets.IndexOf(point);
        if (_traveling || clicked < 0)
            return;
        // 처음 누르면 고르고, 고른 것을 다시 누르면 이동한다.
        if (clicked == _target)
            Travel();
        else
            ChangeTarget(clicked - Mathf.Max(0, _target));
    }

    private void Travel()
    {
        if (_target < 0 || GetTree().GetFirstNodeInGroup(Groups.Player) is not ITraveler traveler)
            return;
        var destination = _targets[_target].ArrivalPoint;
        _traveling = true;
        ScreenFade.Run(this, FadeTime, () =>
        {
            traveler.TravelTo(destination);
            Close();
        }, () => _traveling = false);
    }

    private void Refresh()
    {
        var zone = Shown;
        bool open = zone.HasMap;
        var player = GetTree().GetFirstNodeInGroup(Groups.Player) as Node2D;
        var charms = (player as ICharmHolder)?.Charms.Where(charm => charm.Equipped).ToList() ?? new List<Charm>();

        _title.Text = zone.Area.DisplayName;
        _locked.Visible = !open;
        _view.ShowZone(open ? zone : null, open && zone == _here ? player?.GlobalPosition : null, charms.OfType<CompassCharm>().Any());

        _targets = open && CanTravelFromHere
            ? zone.SavePoints.Where(point => point.IsVisited && point != _standing).OrderBy(point => point.GlobalPosition.X).ToList()
            : new List<SavePoint>();
        _target = -1;
        _view.Select(null);
        ChangeTarget(0);

        _progress.Text = open ? $"탐험도 {Mathf.FloorToInt(zone.Percent + 0.001f)}%" : "탐험도 ???";
        _items.Text = open ? DescribeItems(zone) : "";
        _charms.Text = charms.Count == 0 ? "장착한 장신구 없음" : string.Join("\n", charms.Select(charm => $"{charm.DisplayName}: {charm.Description}"));
        _hint.Text = KeyBindings.Fill("{move_left}/{move_right} 구역 바꾸기   {map} 닫기   ") + (_targets.Count > 0 ? KeyBindings.Fill("{move_up}/{move_down} 세이브 포인트 고르기   {jump} 이동")
            : !open ? "" : _standing == null ? "켜 둔 세이브 포인트에서 열면 이동할 수 있다"
            : !CanTravelFromHere ? "이 구역의 지도가 있어야 이동할 수 있다" : "여기에는 갈 수 있는 다른 세이브 포인트가 없다");
    }

    private static string DescribeItems(ZoneSurvey zone)
    {
        var lines = new List<string> { $"둘러본 곳 {Mathf.FloorToInt(zone.SeenRatio * 100f + 0.001f)}%" };
        lines.AddRange(zone.Collectibles.GroupBy(item => item.Category)
            .Select(group => $"{group.Key} {group.Count(item => item.IsCollected)}/{group.Count()}"));
        if (zone.BossRooms.Count > 0)
            lines.Add($"보스 {zone.BossesCleared}/{zone.BossRooms.Count}");
        return string.Join("\n", lines);
    }
}
