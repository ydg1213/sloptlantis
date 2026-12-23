using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 시작 화면. 새 게임, 불러오기, 다시하기, 설정, 나가기를 고른다. 지금은 검은 배경에 글자만 있다.
/// 메뉴, 세이브 목록, 설정은 한 번에 하나만 보이는 페이지다.
/// </summary>
public partial class TitleScreen : Control
{
    [Export(PropertyHint.File, "*.tscn")] public string GameScene { get; set; } = "res://scenes/zones/World.tscn";

    /// <summary>
    /// 한 번 읽은 게임 장면. 타이틀을 오갈 때 버렸다가 다시 읽으면 장면에 든 C# 리소스가 정리되는 도중에 다시 쓰여
    /// 오류가 날 수 있어서 계속 들고 있는다. 두 번째부터는 불러오기도 빨라진다.
    /// </summary>
    private static PackedScene _game;

    private readonly ISaveStore _store = new FileSaveStore();
    private IReadOnlyList<SaveData> _saves;
    private Control _menu;
    private Control _load;
    private SettingsPanel _settings;
    private Container _list;
    private Button _loadButton;

    public override void _EnterTree() => GameSettings.EnsureLoaded();

    public override void _Ready()
    {
        _menu = GetNode<Control>("Menu");
        _load = GetNode<Control>("Load");
        _settings = GetNode<SettingsPanel>("Settings");
        _list = GetNode<Container>("Load/Scroll/List");
        _loadButton = GetNode<Button>("Menu/LoadGame");
        var continueButton = GetNode<Button>("Menu/Continue");

        RenamedGame.BringSaves();
        _saves = _store.List();
        _loadButton.Disabled = continueButton.Disabled = _saves.Count == 0;
        foreach (var save in _saves)
            _list.AddChild(CreateSaveButton(save));

        GetNode<Button>("Menu/NewGame").Pressed += () => Play(_store.Create());
        _loadButton.Pressed += () => Show(_load);
        continueButton.Pressed += () => Play(_saves[0]);
        GetNode<Button>("Menu/Settings").Pressed += () =>
        {
            Show(_settings);
            _settings.Open();
        };
        GetNode<Button>("Menu/Quit").Pressed += () => GetTree().Quit();
        GetNode<Button>("Load/Back").Pressed += () => Show(_menu);
        _settings.Closed += () => Show(_menu);
        Show(_menu);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel") && !_menu.Visible)
            Show(_menu);
    }

    private void Show(Control page)
    {
        foreach (var other in new[] { _menu, _load, _settings })
            other.Visible = other == page;

        // 키보드와 패드로도 고를 수 있게 첫 항목을 잡아 둔다.
        if (page == _load)
            _list.GetChild<Control>(0).GrabFocus();
        else if (page == _menu)
            GetNode<Control>("Menu/NewGame").GrabFocus();
    }

    private void Play(SaveData save)
    {
        if (save == null)
            return;
        GameSession.Begin(save);
        _game ??= GD.Load<PackedScene>(GameScene);
        GetTree().ChangeSceneToPacked(_game);
    }

    private Button CreateSaveButton(SaveData save)
    {
        int minutes = (int)(save.PlaySeconds / 60);
        string played = minutes >= 60 ? $"{minutes / 60}시간 {minutes % 60}분" : $"{minutes}분";
        string place = string.IsNullOrEmpty(save.ZoneName) ? "시작 지점" : save.ZoneName;
        var button = new Button
        {
            Text = $"세이브 {save.Slot}   {place}   {played}   {save.UpdatedAt.ToLocalTime():yyyy-MM-dd HH:mm}",
            Flat = true,
        };
        button.Pressed += () => Play(save);
        return button;
    }
}
