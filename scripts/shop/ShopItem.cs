using Godot;

namespace Fisola;

/// <summary>상점에 놓이는 장신구 하나. CharmName은 플레이어의 Charms 아래에 있는 노드 이름과 같아야 한다.</summary>
[GlobalClass]
public partial class ShopItem : Resource
{
    [Export] public StringName CharmName { get; set; } = "";
    [Export] public int Price = 40;
    /// <summary>이 번호의 구역에 들어가 본 뒤부터 판다.</summary>
    [Export] public int FromZone = 1;
}
