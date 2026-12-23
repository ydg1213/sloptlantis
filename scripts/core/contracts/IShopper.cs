namespace Fisola;

/// <summary>조개로 물건을 살 수 있는 대상.</summary>
public interface IShopper
{
    /// <summary>조개가 모자라면 아무것도 쓰지 않고 false.</summary>
    bool TrySpendShells(int amount);
}
