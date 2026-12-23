using Godot;

namespace Fisola;

/// <summary>반복해서 트는 곡 하나. 끝까지 가면 LoopStart로 돌아간다. 파일은 tools/make_music.py가 이음새가 들리지 않게 만든다.</summary>
[GlobalClass]
public partial class MusicTrack : Resource
{
    [Export] public AudioStream Stream { get; set; }
    /// <summary>한 바퀴 돈 뒤 돌아갈 곳(초). 그 앞은 처음 한 번만 들리는 도입부다.</summary>
    [Export] public float LoopStart { get; set; }

    /// <summary>반복하도록 맞춰 둔 소리.</summary>
    public AudioStream Looping()
    {
        if (Stream is AudioStreamOggVorbis ogg)
        {
            ogg.Loop = true;
            ogg.LoopOffset = LoopStart;
        }
        return Stream;
    }
}
