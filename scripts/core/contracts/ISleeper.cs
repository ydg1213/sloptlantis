namespace Fisola;

/// <summary>플레이어가 멀리 있으면 멈춰 두는 것(적).</summary>
public interface ISleeper
{
    void SetAsleep(bool asleep);
}
