using Godot;

namespace Fisola;

/// <summary>화산 도마뱀. 체력이 절반이 되면 꼬리를 끊고, 그 꼬리가 혼자 움직이며 함께 덤빈다.</summary>
public partial class LizardPhase : FormPhase
{
    [Export] public Texture2D TailArt { get; set; }
    [Export] public float TailScale = 0.5f;

    protected override void OnChanged() =>
        Stage.Place(new LooseTail { Art = TailArt, ArtScale = TailScale, Stage = Stage },
            new Vector2(Stage.ClampX(Fighter.GlobalPosition.X - Fighter.Facing * 44f, 24f), Stage.Floor));
}
