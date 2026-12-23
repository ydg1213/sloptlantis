namespace Fisola;

/// <summary>물방울 탄에 맞으면 반응하는 것(높은 곳의 스위치 등).</summary>
public interface IShootable
{
    void OnShot();
}
