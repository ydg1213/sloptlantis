using Godot;

namespace Fisola;

/// <summary>상점 주인의 말투 하나. 새 구역이 열릴 때마다 다음 말투로 넘어간다.</summary>
[GlobalClass]
public partial class ShopTone : Resource
{
    /// <summary>대화창의 모습. 이름도 여기 적힌 것을 쓴다.</summary>
    [Export] public DialogueSkin Skin { get; set; }
    /// <summary>이 말투가 된 뒤 처음 말을 걸었을 때.</summary>
    [Export] public string[] Greeting { get; set; } = System.Array.Empty<string>();
    /// <summary>그다음부터.</summary>
    [Export] public string Again { get; set; } = "";
    [Export] public string Browsing { get; set; } = "";
    [Export] public string Bought { get; set; } = "";
    [Export] public string TooPoor { get; set; } = "";
    /// <summary>팔 것이 하나도 없을 때.</summary>
    [Export] public string SoldOut { get; set; } = "";
}
