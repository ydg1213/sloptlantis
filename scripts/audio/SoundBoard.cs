using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 효과음을 낸다. 소리를 내는 노드가 사라져도 소리는 끝까지 나도록 여기서 대신 튼다.
/// 크기는 설정의 효과음 크기(Effects 버스)를 따른다.
/// </summary>
public partial class SoundBoard : Node, ISoundBoard
{
    /// <summary>한꺼번에 낼 수 있는 소리의 수. 넘치면 가장 오래된 소리부터 그친다.</summary>
    [Export] public int Voices = 16;
    /// <summary>같은 소리가 이 시간(초) 안에 또 나면 겹쳐 커지지 않게 건너뛴다.</summary>
    [Export] public float MinGap = 0.05f;

    private readonly List<AudioStreamPlayer> _players = new();
    private readonly Dictionary<SoundEffect, ulong> _playedAt = new();
    private readonly Dictionary<SoundEffect, int> _lastTake = new();
    private AudioStreamPlayer _speaking;
    private int _next;

    /// <summary>소리를 쓰는 노드가 소리판을 찾을 때 쓴다. 없으면 null이다.</summary>
    public static ISoundBoard Of(Node node) =>
        node.IsInsideTree() ? node.GetTree().GetFirstNodeInGroup(Groups.SoundBoard) as ISoundBoard : null;

    public override void _EnterTree()
    {
        AddToGroup(Groups.SoundBoard);
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Ready()
    {
        for (int i = 0; i < Voices; i++)
        {
            var player = new AudioStreamPlayer { Bus = AudioLevels.Effects };
            AddChild(player);
            _players.Add(player);
        }
    }

    public void Play(SoundEffect sound)
    {
        if (sound == null || sound.Takes.Length == 0)
            return;
        ulong now = Time.GetTicksMsec();
        if (_playedAt.TryGetValue(sound, out ulong before) && now - before < MinGap * 1000f)
            return;
        _playedAt[sound] = now;

        if (sound.Speech)
            _speaking?.Stop();
        var player = FreePlayer();
        player.Stream = sound.Takes[NextTake(sound)];
        player.PitchScale = 1f + (float)GD.RandRange(-sound.PitchSpread, sound.PitchSpread);
        player.Play();
        if (sound.Speech)
            _speaking = player;
        else if (_speaking == player)
            _speaking = null;
    }

    private AudioStreamPlayer FreePlayer()
    {
        for (int i = 0; i < _players.Count; i++)
        {
            var player = _players[(_next + i) % _players.Count];
            if (player.Playing)
                continue;
            _next = (_next + i + 1) % _players.Count;
            return player;
        }
        var oldest = _players[_next];
        _next = (_next + 1) % _players.Count;
        return oldest;
    }

    /// <summary>바로 앞에 낸 것과 다른 녹음을 고른다.</summary>
    private int NextTake(SoundEffect sound)
    {
        int count = sound.Takes.Length;
        int take = _lastTake.TryGetValue(sound, out int last) && count > 1
            ? (last + GD.RandRange(1, count - 1)) % count
            : GD.RandRange(0, count - 1);
        _lastTake[sound] = take;
        return take;
    }
}
