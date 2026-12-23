namespace Fisola;

/// <summary>짧은 소리를 내 주는 것.</summary>
public interface ISoundBoard
{
    /// <summary>소리를 낸다. null이면 아무 일도 없다.</summary>
    void Play(SoundEffect sound);
}
