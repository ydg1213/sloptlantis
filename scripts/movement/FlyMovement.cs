using Godot;

namespace Fisola;

/// <summary>중력 없이 방향대로 떠다닌다. 하늘을 나는 적이 쓴다.</summary>
public partial class FlyMovement : MovementState
{
    [Export] public float FlySpeed = 60f;
    [Export] public float FlyAccel = 260f;

    public override void PhysicsUpdate(MovementContext ctx, float delta)
        => ctx.Body.Velocity = ctx.Body.Velocity.MoveToward(ctx.Input.Direction.LimitLength(1f) * FlySpeed, FlyAccel * delta);
}
