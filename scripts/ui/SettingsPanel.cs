using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 설정 화면. 소리 크기와 조작 키를 바꾼다. 시작 화면과 게임 메뉴가 함께 쓴다.
/// 키 칸을 누르면 다음에 누르는 키나 마우스 버튼이 그 칸에 들어가고, Esc를 누르면 그만둔다.
/// </summary>
public partial class SettingsPanel : VBoxContainer
{
    [Signal] public delegate void ClosedEventHandler();

    private readonly List<(string Bus, HSlider Slider)> _sliders = new();
    private readonly List<(string Action, int Slot, Button Button)> _keys = new();
    private Container _rows;
    private Label _message;
    private Button _back;
    private (string Action, int Slot)? _waiting;
    private bool _changed;

    public override void _Ready()
    {
        _rows = GetNode<Container>("Scroll/Rows");
        _message = GetNode<Label>("Message");
        _back = GetNode<Button>("Back");
        _back.Pressed += Close;
        GetNode<Button>("Reset").Pressed += ResetAll;

        AddHeading("소리");
        foreach (var (bus, label) in AudioLevels.Buses)
            AddVolumeRow(bus, label);
        AddHeading("조작");
        foreach (var (action, label) in KeyBindings.Rebindable)
            AddKeyRow(action, label);
    }

    public override void _ExitTree() => SaveIfChanged();

    public void Open()
    {
        Visible = true;
        Refresh("바꿀 칸을 누른 뒤 새 키를 누르세요.");
        _back.GrabFocus();
    }

    public override void _Input(InputEvent @event)
    {
        if (!IsVisibleInTree())
            return;
        if (_waiting is not { } target)
        {
            if (@event.IsActionPressed("ui_cancel"))
            {
                GetViewport().SetInputAsHandled();
                Close();
            }
            return;
        }

        // 키를 기다리는 동안에는 누른 키가 다른 일을 하지 않게 한다. 마우스를 움직이는 것은 그대로 둔다.
        if (@event is not (InputEventKey or InputEventMouseButton or InputEventJoypadButton))
            return;
        GetViewport().SetInputAsHandled();
        if (!@event.IsPressed() || @event.IsEcho())
            return;
        if (@event.IsActionPressed("ui_cancel"))
        {
            _waiting = null;
            Refresh("바꾸지 않았습니다.");
            return;
        }
        if (!KeyBindings.IsAssignable(@event))
            return;

        _waiting = null;
        if (KeyBindings.TryAssign(target.Action, target.Slot, @event, out string owner))
        {
            _changed = true;
            Refresh($"{KeyBindings.LabelOf(target.Action, target.Slot)} 키로 정했습니다.");
        }
        else
            Refresh($"그 키는 '{owner}'의 하나뿐인 키라서 쓸 수 없습니다.");
    }

    private void Close()
    {
        _waiting = null;
        SaveIfChanged();
        EmitSignal(SignalName.Closed);
    }

    private void SaveIfChanged()
    {
        if (_changed)
            GameSettings.Save();
        _changed = false;
    }

    private void ResetAll()
    {
        KeyBindings.ResetAll();
        AudioLevels.ResetAll();
        _changed = true;
        Refresh("모두 처음 설정으로 되돌렸습니다.");
    }

    private void Refresh(string message)
    {
        _message.Text = message;
        foreach (var (bus, slider) in _sliders)
            slider.Value = AudioLevels.Get(bus);
        foreach (var (action, slot, button) in _keys)
        {
            string label = KeyBindings.LabelOf(action, slot);
            button.Text = _waiting == (action, slot) ? "누르세요" : label.Length > 0 ? label : "없음";
        }
    }

    private void AddHeading(string text) => _rows.AddChild(MakeLabel(text, 14));

    private void AddVolumeRow(string bus, string label)
    {
        var row = AddRow(label);
        var slider = new HSlider
        {
            MaxValue = 100,
            Step = 5,
            Value = AudioLevels.Get(bus),
            CustomMinimumSize = new Vector2(160f, 0f),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        var percent = MakeLabel($"{slider.Value}%", 12);
        slider.ValueChanged += value =>
        {
            percent.Text = $"{value}%";
            if (AudioLevels.Get(bus) == (int)value)
                return;
            AudioLevels.Set(bus, (int)value);
            _changed = true;
        };
        row.AddChild(slider);
        row.AddChild(percent);
        _sliders.Add((bus, slider));
    }

    private void AddKeyRow(string action, string label)
    {
        var row = AddRow(label);
        for (int i = 0; i < KeyBindings.SlotCount; i++)
        {
            int slot = i;
            var button = new Button { CustomMinimumSize = new Vector2(100f, 0f) };
            button.AddThemeFontSizeOverride("font_size", 12);
            button.Pressed += () =>
            {
                _waiting = (action, slot);
                Refresh($"'{label}'에 쓸 키를 누르세요. Esc를 누르면 그만둡니다.");
            };
            row.AddChild(button);
            _keys.Add((action, slot, button));
        }
    }

    private HBoxContainer AddRow(string label)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        var name = MakeLabel(label, 12);
        name.CustomMinimumSize = new Vector2(120f, 0f);
        row.AddChild(name);
        _rows.AddChild(row);
        return row;
    }

    private static Label MakeLabel(string text, int size)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }
}
