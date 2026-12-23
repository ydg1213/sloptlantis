using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 소리 크기. 소리를 내는 노드는 Bus를 Music이나 Effects로 정하면 여기서 정한 크기를 따른다.
/// 버스는 default_bus_layout.tres에 있다.
/// </summary>
public static class AudioLevels
{
    /// <summary>배경 음악이 쓰는 버스.</summary>
    public const string Music = "Music";

    /// <summary>짧은 효과음이 쓰는 버스.</summary>
    public const string Effects = "Effects";

    public static readonly IReadOnlyList<(string Bus, string Label)> Buses = new[]
    {
        ("Master", "전체 소리"), (Music, "배경 음악"), (Effects, "효과음"),
    };

    private static readonly Dictionary<string, int> Percents = new();

    public static int Get(string bus) => Percents.GetValueOrDefault(bus, 100);

    public static void Set(string bus, int percent)
    {
        percent = Mathf.Clamp(percent, 0, 100);
        Percents[bus] = percent;
        int index = AudioServer.GetBusIndex(bus);
        if (index < 0)
            return;
        AudioServer.SetBusMute(index, percent == 0);
        AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(Mathf.Max(percent, 1) / 100f));
    }

    public static void ResetAll()
    {
        foreach (var (bus, _) in Buses)
            Set(bus, 100);
    }
}
