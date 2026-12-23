using System.Linq;

namespace Fisola;

/// <summary>
/// 옛 형식의 세이브를 지금 맵에 맞게 고친다. 얻은 능력과 조각은 그대로 두고, 새로 만든 구역의 자리 기록만 지운다.
/// </summary>
public static class SaveUpgrade
{
    /// <summary>2: 1구역을 새로 만들고 2~5구역을 더했다.</summary>
    /// <summary>3: 장신구를 장착해야 효과가 있다.</summary>
    public const int CurrentVersion = 3;
    private const float Zone0Right = 2720f;

    public static void Apply(SaveData save)
    {
        if (save.Version < 2)
        {
            save.Flags = save.Flags.Where(flag => !flag.StartsWith("Zone1/") || flag == "Zone1/Map").ToList();
            save.SeenCells.Remove("Zone1");
            // 새 맵에서는 바위 속일 수 있으므로 마을에서 다시 시작한다.
            if (save.X > Zone0Right)
                save.HasPosition = false;
        }
        // 늘 효과가 있던 장신구 가운데 첫 번째 것만 장착해 둔다.
        if (save.Version < 3)
            save.EquippedCharms = save.Charms.Take(1).ToList();
        save.Version = CurrentVersion;
    }
}
