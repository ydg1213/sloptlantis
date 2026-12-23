using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Fisola;

/// <summary>세이브를 사용자 폴더의 JSON 파일로 보관한다. 세이브 하나가 파일 하나다.</summary>
public class FileSaveStore : ISaveStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly string _folder;

    public FileSaveStore(string folder = "user://saves") => _folder = ProjectSettings.GlobalizePath(folder);

    public IReadOnlyList<SaveData> List()
    {
        var saves = new List<SaveData>();
        if (!Directory.Exists(_folder))
            return saves;

        foreach (var path in Directory.GetFiles(_folder, "save_*.json"))
        {
            try
            {
                if (SlotOf(path) is int slot && JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path)) is { } data)
                {
                    data.Slot = slot;
                    saves.Add(data);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                // 읽지 못한 파일은 목록에서만 빼고 지우지 않는다.
                GD.PushWarning($"세이브를 읽지 못했습니다: {path} ({e.Message})");
            }
        }
        return saves.OrderByDescending(s => s.UpdatedAt).ToList();
    }

    public SaveData Create()
    {
        // 읽지 못한 파일의 번호도 피해서 덮어쓰지 않게 한다.
        int last = Directory.Exists(_folder)
            ? Directory.GetFiles(_folder, "save_*.json").Select(SlotOf).Max() ?? 0
            : 0;
        var data = new SaveData { Version = SaveUpgrade.CurrentVersion, Slot = last + 1, CreatedAt = DateTime.UtcNow };
        return Write(data) ? data : null;
    }

    public bool Write(SaveData data)
    {
        try
        {
            Directory.CreateDirectory(_folder);
            data.UpdatedAt = DateTime.UtcNow;
            // 저장 도중 꺼져도 이전 세이브가 깨지지 않도록 다른 이름으로 쓴 뒤 바꿔 놓는다.
            string path = Path.Combine(_folder, $"save_{data.Slot:000}.json");
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(data, Options));
            File.Move(temporary, path, true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"저장하지 못했습니다: {e.Message}");
            return false;
        }
    }

    private static int? SlotOf(string path) =>
        int.TryParse(Path.GetFileNameWithoutExtension(path)["save_".Length..], out int slot) ? slot : null;
}
