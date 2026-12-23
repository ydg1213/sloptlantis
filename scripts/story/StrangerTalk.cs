using Godot;

namespace Fisola;

/// <summary>망토를 두른 사람이 한 구역에서 하는 말.</summary>
[GlobalClass]
public partial class StrangerTalk : Resource
{
    /// <summary>구역 장면의 이름(Zone1 등).</summary>
    [Export] public string ZoneId = "";
    [Export] public string[] Lines { get; set; } = System.Array.Empty<string>();
}
