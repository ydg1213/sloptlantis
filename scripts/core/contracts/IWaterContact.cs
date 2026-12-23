namespace Fisola;

/// <summary>
/// 물에 들어가고 나오는 것을 알아야 하는 대상. 플레이어와 적 모두 구현한다.
/// </summary>
public interface IWaterContact
{
    void OnWaterEntered(IWaterVolume volume);
    void OnWaterExited(IWaterVolume volume);
}
