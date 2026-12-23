namespace Fisola;

/// <summary>배경 음악을 트는 것. 평소에는 구역의 곡이 흐르고, 보스전처럼 특별한 장면이 잠시 자리를 차지할 수 있다.</summary>
public interface IJukebox
{
    /// <summary>평소에 흐를 곡을 정한다.</summary>
    void SetTheme(MusicTrack track);

    /// <summary>평소 곡 대신 이 곡을 튼다. null이면 조용해진다.</summary>
    void Feature(MusicTrack track);

    /// <summary>특별한 장면을 끝내고 평소 곡으로 돌아간다.</summary>
    void EndFeature();
}
