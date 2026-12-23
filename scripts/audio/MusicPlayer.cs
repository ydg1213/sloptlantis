using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 배경 음악. 곡이 바뀌면 앞 곡을 줄이면서 새 곡을 키운다. 구역의 곡은 듣던 곳을 기억했다가 이어서 튼다.
/// 소리 크기는 설정의 배경 음악 크기(Music 버스)를 따르고, 게임을 멈춰도 계속 흐른다.
/// </summary>
public partial class MusicPlayer : Node, IJukebox
{
    /// <summary>구역의 곡으로 바뀔 때 걸리는 시간(초).</summary>
    [Export] public float ThemeFade = 2f;
    /// <summary>보스 곡처럼 특별한 곡으로 바뀔 때 걸리는 시간(초).</summary>
    [Export] public float FeatureFade = 0.5f;
    [Export] public float SilenceFade = 1.2f;

    private readonly Dictionary<MusicTrack, float> _bookmarks = new();
    private MusicTrack _theme;
    private MusicTrack _feature;
    private bool _featuring;
    private AudioStreamPlayer _player;

    /// <summary>지금 흐르는 곡. 조용하면 null이다.</summary>
    public MusicTrack Current { get; private set; }

    public override void _EnterTree()
    {
        AddToGroup(Groups.Jukebox);
        ProcessMode = ProcessModeEnum.Always;
    }

    public void SetTheme(MusicTrack track)
    {
        _theme = track;
        Refresh();
    }

    public void Feature(MusicTrack track)
    {
        _feature = track;
        _featuring = true;
        Refresh();
    }

    public void EndFeature()
    {
        _featuring = false;
        Refresh();
    }

    private void Refresh()
    {
        var next = _featuring ? _feature : _theme;
        if (next == Current)
            return;
        float fade = next == null ? SilenceFade : _featuring ? FeatureFade : ThemeFade;
        FadeOut(fade);
        Current = next;
        if (next != null)
            FadeIn(next, fade);
    }

    private void FadeOut(float seconds)
    {
        if (_player == null)
            return;
        _bookmarks[Current] = _player.GetPlaybackPosition();
        var leaving = _player;
        _player = null;
        var tween = leaving.CreateTween();
        tween.TweenProperty(leaving, "volume_linear", 0f, seconds);
        tween.TweenCallback(Callable.From(leaving.QueueFree));
    }

    private void FadeIn(MusicTrack track, float seconds)
    {
        // 구역의 곡만 이어서 틀고, 특별한 곡은 늘 처음부터 튼다.
        float from = _featuring ? 0f : _bookmarks.GetValueOrDefault(track);
        _player = new AudioStreamPlayer { Stream = track.Looping(), Bus = AudioLevels.Music };
        AddChild(_player);
        _player.Play(from);
        // 처음부터 트는 특별한 곡은 첫 박을 살리려고 서서히 키우지 않는다.
        if (_featuring)
            return;
        _player.VolumeLinear = 0f;
        _player.CreateTween().TweenProperty(_player, "volume_linear", 1f, seconds);
    }
}
