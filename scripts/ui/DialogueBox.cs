using System;
using Godot;

namespace Fisola;

/// <summary>대사 상자. 글자가 하나씩 나오고, 누르면 남은 글자를 마저 보여 준 뒤 다음 대사로 넘어간다.</summary>
public partial class DialogueBox : CanvasLayer, IDialogue
{
    [Export] public Label SpeakerLabel { get; set; }
    [Export] public Label TextLabel { get; set; }
    [Export] public Label HintLabel { get; set; }
    /// <summary>대사와 함께 소리를 내는 이들. 여기에 없는 이는 조용히 말한다.</summary>
    [Export] public SpeakerVoice[] Voices { get; set; } = Array.Empty<SpeakerVoice>();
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

    private void Speak(DialogueLine line)
    {
        var voice = Array.Find(Voices, entry => entry.Speaker == line.Speaker);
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
            SpeakerLabel.Text = _lines[_index].Speaker;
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
