using Godot;

namespace Fisola;

/// <summary>말하는 이마다 다른 대화창 모습. 새 인물은 이 리소스를 하나 더 만들어 DialogueBox의 Skins에 넣으면 된다.</summary>
[GlobalClass]
public partial class DialogueSkin : Resource
{
    /// <summary>대사에 적힌 이름과 같아야 한다.</summary>
    [Export] public string Speaker { get; set; } = "";
    [Export] public StyleBox Panel { get; set; }
    [Export] public StyleBox NamePlate { get; set; }
    [Export] public Texture2D Portrait { get; set; }
    [Export] public Color NameColor = Colors.White;
    [Export] public Color TextColor = Colors.White;
    /// <summary>얼굴을 오른쪽에 둔다. 피솔라와 마주 보는 이들이 쓴다.</summary>
    [Export] public bool OnRight = true;
}
