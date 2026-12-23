using Godot;

namespace Fisola;

/// <summary>적이 바라보는 쪽으로 그림을 좌우 반전한다. 원본 그림은 오른쪽을 본다.</summary>
public partial class EnemyFacing : Node
{
    [Export] public EnemyBrain Brain { get; set; }
    [Export] public AnimatedSprite2D Sprite { get; set; }

    public override void _Process(double delta) => Sprite.FlipH = Brain.Facing < 0f;
}
