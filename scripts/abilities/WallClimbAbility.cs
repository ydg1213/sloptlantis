using Godot;

namespace Fisola;

/// <summary>
/// 벽타기. 공중에서 벽 쪽으로 누르면 달라붙고, 위아래로 오르내리며, 점프로 벽을 차고 뛴다.
/// 반대쪽을 누르면 떨어진다. 붙어 있는 동안 공중 점프가 다시 채워진다.
/// </summary>
public partial class WallClimbAbility : Ability
{
    [Export] public float ClimbSpeed = 80f;
    /// <summary>아무것도 누르지 않을 때 천천히 미끄러지는 속도.</summary>
    [Export] public float SlideSpeed = 18f;
    /// <summary>벽을 차고 뛸 때의 속도. X는 벽의 반대쪽이다.</summary>
    [Export] public Vector2 Kick = new(170f, -275f);
    /// <summary>이보다 빨리 솟구치는 동안에는 달라붙지 않아 점프가 끊기지 않는다.</summary>
    [Export] public float MaxRiseToGrab = 60f;
    [Export] public float Reach = 2f;

    /// <summary>붙어 있는 벽의 방향. 0이면 붙어 있지 않다.</summary>
    private float _side;
    private float _pause;

    public override void Interrupt() => _side = 0f;

    public override void OnRespawned() => _side = 0f;

    public override bool TryMove(MovementContext ctx, float delta)
    {
        _pause = Mathf.Max(0f, _pause - delta);
        var body = ctx.Body;
        var input = ctx.Input.Direction;
        if (ctx.IsSwimming)
        {
            _side = 0f;
            return false;
        }

        if (_side == 0f)
        {
            if (_pause > 0f || body.IsOnFloor() || Mathf.Abs(input.X) < 0.3f || body.Velocity.Y < -MaxRiseToGrab || !Touches(body, Mathf.Sign(input.X)))
                return false;
            _side = Mathf.Sign(input.X);
        }

        if (input.X * _side < -0.3f || (body.IsOnFloor() && input.Y >= 0f))
        {
            _side = 0f;
            return false;
        }

        foreach (var ability in ctx.Abilities)
            ability.OnGrounded(ctx);

        if (ctx.Input.JumpPressed)
        {
            body.Velocity = new Vector2(-_side * Kick.X, Kick.Y);
            _side = 0f;
            _pause = 0.15f;
            return true;
        }

        if (!Touches(body, _side))
        {
            // 벽의 끝을 넘었다. 위로 오르던 중이면 턱 위로 살짝 올라선다.
            body.Velocity = input.Y < 0f ? new Vector2(_side * 100f, -130f) : new Vector2(0f, body.Velocity.Y);
            _side = 0f;
            return true;
        }

        float climb = Mathf.Abs(input.Y) > 0.3f ? Mathf.Sign(input.Y) * ClimbSpeed : SlideSpeed;
        body.Velocity = new Vector2(_side * 20f, climb);
        return true;
    }

    private bool Touches(CharacterBody2D body, float side) => body.TestMove(body.GlobalTransform, new Vector2(side * Reach, 0f));
}
