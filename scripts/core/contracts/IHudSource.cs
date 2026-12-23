namespace Fisola;

/// <summary>HUD가 화면에 그릴 값을 꺼내 오는 대상.</summary>
public interface IHudSource
{
    IReadOnlyHealth Health { get; }
    IReadOnlyBreath Breath { get; }
    IReadOnlyInventory Inventory { get; }
}
