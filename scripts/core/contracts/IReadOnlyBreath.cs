namespace Fisola;

/// <summary>호흡을 읽기만 하는 쪽(UI 등)에 보여 주는 면.</summary>
public interface IReadOnlyBreath
{
    float Current { get; }
    float Max { get; }
    float Ratio { get; }
}
