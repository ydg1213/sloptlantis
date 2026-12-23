using System;
using System.IO;
using Godot;

namespace Fisola;

/// <summary>
/// 게임 이름을 바꾸면 사용자 폴더도 바뀐다. 옛 이름으로 저장한 세이브를 새 폴더로 한 번 복사해 온다. 옛 폴더는 그대로 둔다.
/// </summary>
public static class RenamedGame
{
    private const string OldName = "예";

    public static void BringSaves()
    {
        string now = ProjectSettings.GlobalizePath("user://saves");
        string before = Path.Combine(ProjectSettings.GlobalizePath("user://"), "..", OldName, "saves");
        if (Directory.Exists(now) || !Directory.Exists(before))
            return;
        try
        {
            Directory.CreateDirectory(now);
            foreach (var path in Directory.GetFiles(before, "save_*.json"))
                File.Copy(path, Path.Combine(now, Path.GetFileName(path)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"옛 세이브를 가져오지 못했습니다: {e.Message}");
        }
    }
}
