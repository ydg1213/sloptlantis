using Godot;

namespace Fisola;

/// <summary>설정을 파일로 보관한다. 세이브와 따로라서 모든 세이브가 같은 설정을 쓴다.</summary>
public static class GameSettings
{
    private const string FilePath = "user://settings.cfg";
    private const string KeySection = "keys";
    private const string AudioSection = "audio";

    private static bool _loaded;

    /// <summary>기본 키를 등록하고 저장된 설정을 입힌다. 화면이 열릴 때마다 불러도 한 번만 일한다.</summary>
    public static void EnsureLoaded()
    {
        if (_loaded)
            return;
        _loaded = true;
        InputSetup.EnsureActions();
        KeyBindings.CaptureDefaults();

        var file = new ConfigFile();
        if (file.Load(FilePath) != Error.Ok)
            return;
        foreach (var (action, _) in KeyBindings.Rebindable)
            KeyBindings.Import(action, file.GetValue(KeySection, action, "").AsString());
        foreach (var (bus, _) in AudioLevels.Buses)
            AudioLevels.Set(bus, file.GetValue(AudioSection, bus, 100).AsInt32());
    }

    public static void Save()
    {
        var file = new ConfigFile();
        foreach (var (action, _) in KeyBindings.Rebindable)
            file.SetValue(KeySection, action, KeyBindings.Export(action));
        foreach (var (bus, _) in AudioLevels.Buses)
            file.SetValue(AudioSection, bus, AudioLevels.Get(bus));
        var error = file.Save(FilePath);
        if (error != Error.Ok)
            GD.PushError($"설정을 저장하지 못했습니다: {error}");
    }
}
