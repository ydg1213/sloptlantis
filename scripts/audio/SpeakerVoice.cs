using Godot;

namespace Fisola;

/// <summary>대사가 나올 때 말하는 이가 내는 소리. 문장 부호를 보고 말투를 고른다.</summary>
[GlobalClass]
public partial class SpeakerVoice : Resource
{
    /// <summary>대사 상자에 적히는 이름.</summary>
    [Export] public string Speaker { get; set; } = "";
    [Export] public SoundEffect Calm { get; set; }
    [Export] public SoundEffect Asking { get; set; }
    [Export] public SoundEffect Shouting { get; set; }

    public SoundEffect For(string line) =>
        line.Contains('!') ? Shouting ?? Calm : line.Contains('?') ? Asking ?? Calm : Calm;
}
