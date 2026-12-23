using System;
using Godot;

namespace Fisola;

/// <summary>짧은 소리 하나. 녹음이 여러 개면 번갈아 나와서 같은 소리가 되풀이되는 느낌을 줄인다. 파일은 tools/make_sounds.py가 만든다.</summary>
[GlobalClass]
public partial class SoundEffect : Resource
{
    [Export] public AudioStream[] Takes { get; set; } = Array.Empty<AudioStream>();
    /// <summary>날 때마다 음높이를 이 비율 안에서 조금씩 바꾼다.</summary>
    [Export] public float PitchSpread { get; set; }
    /// <summary>말소리인지. 말소리는 한 번에 하나만 나고, 새로 나면 앞의 것이 그친다.</summary>
    [Export] public bool Speech { get; set; }
}
