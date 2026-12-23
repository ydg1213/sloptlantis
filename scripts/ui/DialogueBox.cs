using System;
using Godot;

namespace Fisola;

/// <summary>대사 상자. 말하는 이에 따라 창의 모습과 얼굴이 바뀐다. 글자가 하나씩 나오고, 누르면 남은 글자를 마저 보여 준 뒤 다음 대사로 넘어간다.</summary>
public partial class DialogueBox : CanvasLayer, IDialogue
{
    [Export] public Label SpeakerLabel { get; set; }
    [Export] public Label TextLabel { get; set; }
    [Export] public Label HintLabel { get; set; }
    /// <summary>대사와 함께 소리를 내는 이들. 여기에 없는 이는 조용히 말한다.</summary>
    [Export] public SpeakerVoice[] Voices { get; set; } = Array.Empty<SpeakerVoice>();
    /// <summary>인물마다 다른 창 모습. 여기에 없는 이는 DefaultSkin으로 말한다. "사내#인간"처럼 # 뒤에 적은 것은 보이지 않고 창을 고를 때만 쓴다.</summary>
    [Export] public DialogueSkin[] Skins { get; set; } = Array.Empty<DialogueSkin>();
    [Export] public DialogueSkin DefaultSkin { get; set; }
    [Export] public Panel Box { get; set; }
    [Export] public Panel NamePlate { get; set; }
    [Export] public TextureRect Portrait { get; set; }
    /// <summary>얼굴이 차지하는 너비와 창 안쪽 여백.</summary>
    [Export] public float PortraitWidth = 72f;
    [Export] public float Margin = 16f;
    [Export] public float LettersPerSecond = 28f;
    /// <summary>저절로 넘어가는 대사가 다 나온 뒤 머무는 시간(초).</summary>
    [Export] public float HoldTime = 1.3f;

    private DialogueLine[] _lines = Array.Empty<DialogueLine>();
    private bool _waitForKey;
    private Action _finished;
    private Action<int> _lineShown;
    private int _index;
    private float _shown;
    private float _held;

    public override void _Ready()
    {
        AddToGroup(Groups.Dialogue);
        Visible = false;
    }

    public void Say(DialogueLine[] lines, bool waitForKey, Action finished, Action<int> lineShown = null)
    {
        if (lines.Length == 0)
        {
            finished?.Invoke();
            return;
        }
        _lines = lines;
        _waitForKey = waitForKey;
        _finished = finished;
        _lineShown = lineShown;
        _index = -1;
        HintLabel.Text = waitForKey ? KeyBindings.Fill("{interact} 다음") : "";
        Visible = true;
        Next();
    }

    public void Hush()
    {
        Visible = false;
        _finished = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Visible)
            return;
        bool complete = _shown >= TextLabel.Text.Length;
        _shown += LettersPerSecond * (float)delta;
        TextLabel.VisibleCharacters = Mathf.Min((int)_shown, TextLabel.Text.Length);
        if (complete)
            _held += (float)delta;

        if (_waitForKey && AdvancePressed())
        {
            if (complete)
                Next();
            else
                _shown = TextLabel.Text.Length;
        }
        else if (!_waitForKey && _held >= HoldTime)
        {
            Next();
        }
    }

    private void Wear(string speaker)
    {
        string shown = speaker.Split('#')[0];
        SpeakerLabel.Text = shown;
        var skin = Array.Find(Skins, one => one.Speaker == speaker) ?? DefaultSkin;
        if (skin == null)
            return;
        Box.AddThemeStyleboxOverride("panel", skin.Panel);
        NamePlate.AddThemeStyleboxOverride("panel", skin.NamePlate);
        SpeakerLabel.AddThemeColorOverride("font_color", skin.NameColor);
        TextLabel.AddThemeColorOverride("font_color", skin.TextColor);
        HintLabel.AddThemeColorOverride("font_color", skin.TextColor);

        Portrait.Texture = skin.Portrait;
        float room = skin.Portrait == null ? 0f : PortraitWidth;
        float width = Box.Size.X;
        Portrait.Position = new Vector2(skin.OnRight ? width - Margin / 2f - room : Margin / 2f, Portrait.Position.Y);
        float left = skin.OnRight ? Margin : Margin / 2f + room + 6f;
        float right = skin.OnRight ? width - Margin / 2f - room - 6f : width - Margin;
        TextLabel.Position = new Vector2(left, TextLabel.Position.Y);
        TextLabel.Size = new Vector2(right - left, TextLabel.Size.Y);
        HintLabel.Position = new Vector2(right - HintLabel.Size.X, HintLabel.Position.Y);

        float plate = SpeakerLabel.GetThemeFont("font").GetStringSize(shown, HorizontalAlignment.Left, -1, SpeakerLabel.GetThemeFontSize("font_size")).X + 28f;
        NamePlate.Size = new Vector2(plate, NamePlate.Size.Y);
        NamePlate.Position = new Vector2(skin.OnRight ? width - plate - Margin : Margin, NamePlate.Position.Y);
        NamePlate.Visible = shown.Length > 0;
    }

    private void Speak(DialogueLine line)
    {
        var voice = Array.Find(Voices, entry => entry.Speaker == line.Speaker.Split('#')[0]);
        SoundBoard.Of(this)?.Play(voice?.For(line.Text));
    }

    private static bool AdvancePressed() =>
        Input.IsActionJustPressed(InputSetup.Interact) || Input.IsActionJustPressed(InputSetup.Jump) || Input.IsActionJustPressed(InputSetup.Attack);

    private void Next()
    {
        _index++;
        _shown = 0f;
        _held = 0f;
        if (_index < _lines.Length)
        {
            Wear(_lines[_index].Speaker);
            TextLabel.Text = _lines[_index].Text;
            TextLabel.VisibleCharacters = 0;
            Speak(_lines[_index]);
            _lineShown?.Invoke(_index);
            return;
        }
        var finished = _finished;
        Hush();
        finished?.Invoke();
    }
}
