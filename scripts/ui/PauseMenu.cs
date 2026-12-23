using Godot;

namespace Fisola;

/// <summary>
/// Esc로 여닫는 메뉴. 저장, 설정, 타이틀을 고른다.
/// 저장은 진행도를 바로 적는다. 이어할 때의 위치는 쓰러졌을 때와 같은 마지막 세이브 포인트다.
/// </summary>
public partial class PauseMenu : PausingScreen
{
    [Export] public SaveKeeper Keeper { get; set; }
    [Export(PropertyHint.File, "*.tscn")] public string TitleScene { get; set; } = "res://scenes/ui/Title.tscn";

    private Control _menu;
    private Control _frame;
    private SettingsPanel _settings;
    private Button _save;
    private Label _message;
    private bool _saved;
    private bool _warned;

    public override void _Ready()
    {
        base._Ready();
        _menu = GetNode<Control>("Page/Menu");
        _frame = GetNode<Control>("Page/Frame");
        _settings = GetNode<SettingsPanel>("Page/Settings");
        _save = GetNode<Button>("Page/Menu/Save");
        _message = GetNode<Label>("Page/Menu/Message");
        _save.Pressed += Save;
        GetNode<Button>("Page/Menu/Settings").Pressed += OpenSettings;
        GetNode<Button>("Page/Menu/Title").Pressed += GoToTitle;
        _settings.Closed += ShowMenu;
    }

    // 지도나 인벤토리가 Esc로 닫힐 때 이어서 열리지 않도록, 남은 입력만 받는다.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsEcho())
            return;
        if (Visible)
        {
            if (!@event.IsActionPressed(InputSetup.Pause) && !@event.IsActionPressed("ui_cancel"))
                return;
            Close();
        }
        else
        {
            if (!@event.IsActionPressed(InputSetup.Pause) || !TryOpen())
                return;
            _saved = _warned = false;
            _save.Disabled = !Keeper.CanSave;
            _message.Text = Keeper.CanSave ? "" : "타이틀에서 시작한 게임만 저장할 수 있다.";
            ShowMenu();
        }
        GetViewport().SetInputAsHandled();
    }

    private void ShowMenu()
    {
        _settings.Visible = false;
        _menu.Visible = _frame.Visible = true;
        GetNode<Button>(_save.Disabled ? "Page/Menu/Settings" : "Page/Menu/Save").GrabFocus();
    }

    private void OpenSettings()
    {
        _menu.Visible = _frame.Visible = false;
        _settings.Open();
    }

    private void Save()
    {
        _saved = Keeper.Save();
        _message.Text = _saved ? "저장했다. 이어하면 마지막 세이브 포인트에서 시작한다." : "저장하지 못했다.";
    }

    private void GoToTitle()
    {
        if (Keeper.CanSave && !_saved && !_warned)
        {
            _warned = true;
            _message.Text = "저장하지 않은 진행은 사라진다. 그래도 나가려면 한 번 더 누르자.";
            return;
        }
        GetTree().Paused = false;
        GetTree().ChangeSceneToFile(TitleScene);
    }
}
