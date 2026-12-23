using System.Collections.Generic;

namespace Fisola;

/// <summary>물건을 늘어놓고 사고팔게 해 주는 화면.</summary>
public interface IShopCounter
{
    void Open(IReadOnlyList<ShopItem> stock, ShopTone tone);
}
