namespace Fisola;

/// <summary>숨을 쉬는 대상. 숨구멍 같은 공기 공급원 안에 있으면 호흡이 줄지 않는다.</summary>
public interface IBreather
{
    void AddAirSource();
    void RemoveAirSource();
}
