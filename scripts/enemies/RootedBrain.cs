using Godot;

namespace Fisola;

/// <summary>한자리에 붙어서 플레이어 쪽을 바라보기만 한다. 공격은 Shooter 같은 부품이 맡는다.</summary>
public partial class RootedBrain : EnemyBrain
{
    [Export] public float SightRadius = 180f;

    protected override void Think(CharacterBody2D body, float delta)
    {
        Direction = Vector2.Zero;
        if (EnemySight.Find(body, SightRadius, false) is { } target)
            Facing = target.X >= body.GlobalPosition.X ? 1f : -1f;
    }
}
