using System;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>플레이어가 있는 구역의 곡을 평소 곡으로 정한다.</summary>
public partial class ZoneMusic : Node
{
    [Export] public ZoneTheme[] Themes { get; set; } = Array.Empty<ZoneTheme>();
    /// <summary>구역이 바뀌었는지 살피는 간격(초).</summary>
    [Export] public float Interval = 0.2f;

    private ZoneArea _zone;
    private float _timer;

    public override void _PhysicsProcess(double delta)
    {
        _timer -= (float)delta;
        if (_timer > 0f || GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
            return;
        _timer = Interval;
        var zone = GetTree().GetNodesInGroup(Groups.Zones).OfType<ZoneArea>().FirstOrDefault(area => area.Bounds.HasPoint(player.GlobalPosition));
        if (zone == null || zone == _zone)
            return;
        _zone = zone;
        var theme = Themes.FirstOrDefault(entry => entry.ZoneId == zone.ZoneId);
        (GetTree().GetFirstNodeInGroup(Groups.Jukebox) as IJukebox)?.SetTheme(theme?.Track);
    }
}
