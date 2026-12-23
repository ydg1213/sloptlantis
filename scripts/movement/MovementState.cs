using Godot;

namespace Fisola;

/// <summary>
/// 이동 방식 하나(지상, 수중 등). 새 방식은 이 클래스를 상속해 추가하고, 기존 상태는 고치지 않는다.
/// </summary>
public abstract partial class MovementState : Node
{
    public virtual void Enter(MovementContext ctx) { }

    public virtual void Exit(MovementContext ctx) { }

    /// <summary>속도를 계산해 ctx.Body.Velocity에 넣는다. MoveAndSlide는 주인이 부른다.</summary>
    public abstract void PhysicsUpdate(MovementContext ctx, float delta);
}
