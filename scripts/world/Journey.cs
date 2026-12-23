using System.Linq;
using Godot;

namespace Fisola;

/// <summary>플레이어가 어느 구역까지 와 봤는지 적는다. 1구역부터 처음 들어선 순간 이름표를 남긴다.</summary>
public partial class Journey : Node
{
    private const string EntryMark = "/Entered";
    private const string ZonePrefix = "Zone";
    private string _last = "";

    /// <summary>와 본 구역 가운데 가장 큰 번호. 마을을 벗어난 적이 없으면 0.</summary>
    public static int Farthest => GameSession.Flags.Where(IsEntry).Select(NumberOf).DefaultIfEmpty(0).Max();

    public static string FlagOf(string zoneId) => zoneId + EntryMark;

    public static bool IsEntry(string flag) => flag.EndsWith(EntryMark);

    public override void _PhysicsProcess(double delta)
    {
        if (GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
            return;
        var zone = GetTree().GetNodesInGroup(Groups.Zones).OfType<ZoneArea>().FirstOrDefault(area => area.Bounds.HasPoint(player.GlobalPosition));
        if (zone == null || zone.ZoneId == _last)
            return;
        _last = zone.ZoneId;
        if (NumberOf(_last) > 0)
            GameSession.Raise(FlagOf(_last));
    }

    private static int NumberOf(string text)
    {
        string digits = new(text.Skip(ZonePrefix.Length).TakeWhile(char.IsDigit).ToArray());
        return text.StartsWith(ZonePrefix) && int.TryParse(digits, out int number) ? number : 0;
    }
}
