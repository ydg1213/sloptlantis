using Godot;

namespace Fisola;

/// <summary>수류 대시. 물속에서 짧게 돌진하며, 돌진하는 동안에는 해류에 떠밀리지 않는다.</summary>
public partial class CurrentDashAbility : Ability
{
    [Export] public float Speed = 400f;
    [Export] public float Duration = 0.26f;
    [Export] public float Cooldown = 0.4f;
    /// <summary>돌진이 끝나거나 물 밖으로 나갔을 때 남는 속도.</summary>
    [Export] public float ExitSpeed = 110f;

    private float _time;
    private float _cooldown;
    private Vector2 _direction;
    private float _facing = 1f;

    public override void Interrupt() => _time = 0f;

    public override void OnRespawned() => _time = _cooldown = 0f;

    public override bool TryMove(MovementContext ctx, float delta)
    {
        _cooldown = Mathf.Max(0f, _cooldown - delta);
        var input = ctx.Input.Direction;
        if (Mathf.Abs(input.X) > 0.1f)
            _facing = Mathf.Sign(input.X);

        if (_time > 0f)
        {
            _time -= delta;
            // 수면을 뚫고 나가면 멈춘다. 돌진으로 땅 위의 높은 곳에 오를 수 없게 한다.
            if (_time > 0f && ctx.IsSwimming)
            {
                ctx.Body.Velocity = _direction * Speed;
                return true;
            }
            _time = 0f;
            ctx.Body.Velocity = _direction * ExitSpeed;
            return false;
        }

        if (_cooldown > 0f || !ctx.IsSwimming || !Input.IsActionJustPressed(InputSetup.Dash))
            return false;
        _direction = input == Vector2.Zero ? new Vector2(_facing, 0f) : input.Normalized();
        _time = Duration;
        _cooldown = Duration + Cooldown;
        ctx.Body.Velocity = _direction * Speed;
        Splash.Burst(ctx.Body, -_direction, 18, 60f, new Color(0.75f, 0.95f, 1f, 0.8f));
        return true;
    }
}
