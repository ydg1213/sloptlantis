using Godot;

namespace Fisola;

/// <summary>
/// 수중 이동: 중력 없이 8방향 자유 유영, 약한 부력, 수면에 떠 있기, 수면 점프.
/// 플레이어와 적이 함께 쓴다. 호흡은 여기서 다루지 않는다.
/// </summary>
public partial class SwimMovement : MovementState
{
    [Export] public float SwimSpeed = 120f;
    [Export] public float SwimAccel = 500f;
    [Export] public float SwimDrag = 300f;
    /// <summary>입력이 없을 때 위로 떠오르는 속도. 수면에 닿으면 그 자리에 떠 있는다.</summary>
    [Export] public float Buoyancy = 40f;
    [Export] public float SurfaceJumpVelocity = -319f;
    /// <summary>몸 중심이 수면 아래 이 거리 안에 있을 때 점프하면 물 밖으로 뛰어오른다.</summary>
    [Export] public float SurfaceJumpWindow = 10f;
    /// <summary>물에 뛰어들 때 남는 속도의 비율.</summary>
    [Export] public float SplashDamping = 0.5f;
    [Export] public float SurfaceJumpDuration = 0.25f;

    /// <summary>해류 속에서 떠밀리는 속도에 얼마나 빨리 따라가는지(가속의 배율).</summary>
    [Export] public float CurrentGrip = 6f;

    private float _surfaceJumpTimer;

    public override void Enter(MovementContext ctx)
    {
        ctx.Body.Velocity *= SplashDamping;
        _surfaceJumpTimer = 0f;
        foreach (var ability in ctx.Abilities)
            ability.OnEnteredWater(ctx);
    }

    public override void PhysicsUpdate(MovementContext ctx, float delta)
    {
        var body = ctx.Body;
        Vector2 v = body.Velocity;
        Vector2 input = ctx.Input.Direction;

        if (ctx.Flow != Vector2.Zero)
            v = v.MoveToward(input.LimitLength(1f) * SwimSpeed + ctx.Flow, SwimAccel * CurrentGrip * delta);
        else if (input != Vector2.Zero)
            v = v.MoveToward(input.LimitLength(1f) * SwimSpeed, SwimAccel * delta);
        else
            v = v.MoveToward(new Vector2(0f, -Buoyancy), SwimDrag * delta);

        float depth = ctx.Water.DepthOf(body.GlobalPosition.Y);
        _surfaceJumpTimer = Mathf.Max(0f, _surfaceJumpTimer - delta);

        if (ctx.Input.JumpPressed && depth <= SurfaceJumpWindow)
        {
            v.Y = SurfaceJumpVelocity;
            _surfaceJumpTimer = SurfaceJumpDuration;
            ctx.JumpCutLockTime = SurfaceJumpDuration;
        }
        else if (_surfaceJumpTimer > 0f)
        {
            // 수면 점프 도중에는 물 밖으로 나갈 때까지 속도를 유지한다.
            v.Y = SurfaceJumpVelocity;
        }
        else if (depth + v.Y * delta < 1f && v.Y < 0f)
        {
            // 헤엄만으로는 수면 위로 나가지 않는다. 수면에서는 떠 있고, 나가려면 점프한다.
            v.Y = 0f;
            body.GlobalPosition = new Vector2(body.GlobalPosition.X, ctx.Water.SurfaceY + 1f);
        }

        body.Velocity = v;
    }
}
