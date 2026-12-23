using Godot;

namespace Fisola;

/// <summary>구역과 그 구역에서 흐르는 곡의 짝.</summary>
[GlobalClass]
public partial class ZoneTheme : Resource
{
    /// <summary>구역 장면의 이름(ZoneArea.ZoneId).</summary>
    [Export] public string ZoneId { get; set; } = "";
    [Export] public MusicTrack Track { get; set; }
}
