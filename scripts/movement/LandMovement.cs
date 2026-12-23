using Godot;

namespace Fisola;

/// <summary>
/// 지상 이동: 달리기, 점프(코요테 타임, 입력 버퍼, 짧게 누르면 낮게), 중력.
/// 공중 점프 같은 추가 동작은 능력(Ability)에 맡긴다.
/// </summary>
public partial class LandMovement : MovementState
{
    [Export] public float RunSpeed = 140f;
    [Export] public float RunAccel = 1200f;
    [Export] public float RunDecel = 1600f;
    [Export] public float Gravity = 900f;
    [Export] public float MaxFallSpeed = 400f;
    [Export] public float JumpVelocity = -275f;
    [Export] public float JumpCutMultiplier = 0.5f;
    [Export] public float CoyoteTime = 0.1f;
    [Export] public float JumpBufferTime = 0.12f;

    private float _coyoteTimer;
    private float _jumpBufferTimer;

    public override void Enter(MovementContext ctx)
    {
        _coyoteTimer = 0f;
        _jumpBufferTimer = 0f;
    }

    public override void PhysicsUpdate(MovementContext ctx, float delta)
    {
        var body = ctx.Body;
        var input = ctx.Input;
        Vector2 v = body.Velocity;

        float dir = input.Direction.X;
        float accel = Mathf.Abs(dir) > 0.01f ? RunAccel : RunDecel;
        v.X = Mathf.MoveToward(v.X, dir * RunSpeed, accel * delta);

        if (body.IsOnFloor())
        {
            _coyoteTimer = CoyoteTime;
            foreach (var ability in ctx.Abilities)
                ability.OnGrounded(ctx);
        }
        else
        {
            _coyoteTimer -= delta;
        }

        _jumpBufferTimer = input.JumpPressed ? JumpBufferTime : Mathf.Max(0f, _jumpBufferTimer - delta);

        if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
        {
            v.Y = JumpVelocity;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
        }
        else if (input.JumpPressed && _coyoteTimer <= 0f && TryAbilityAirJump(ctx, ref v))
        {
            _jumpBufferTimer = 0f;
        }

        if (input.JumpReleased && v.Y < 0f && ctx.JumpCutLockTime <= 0f)
            v.Y *= JumpCutMultiplier;

        ctx.JumpCutLockTime = Mathf.Max(0f, ctx.JumpCutLockTime - delta);
        v.Y = Mathf.Min(v.Y + Gravity * delta, MaxFallSpeed);
        body.Velocity = v;
    }

    private static bool TryAbilityAirJump(MovementContext ctx, ref Vector2 velocity)
    {
        foreach (var ability in ctx.Abilities)
        {
            if (ability.TryAirJump(ctx, out float jumpVelocity))
            {
                velocity.Y = jumpVelocity;
                return true;
            }
        }
        return false;
    }
}
