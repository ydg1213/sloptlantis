using Godot;

namespace Fisola;

/// <summary>
/// 꼬리 내려찍기. 공중에서 아래와 공격을 함께 누르면 곧장 떨어져 주위의 적을 때리고, 발밑의 IBreakable을 부순다.
/// </summary>
public partial class TailSlamAbility : Ability
{
    [Export] public float FallSpeed = 520f;
    [Export] public CombatSounds Sounds { get; set; }
    [Export] public int Damage = 3;
    [Export] public Vector2 HitSize = new(64f, 30f);

    /// <summary>스킬이 올리는 피해 비율.</summary>
    public float DamageRate { get; set; }

    private bool _slamming;
    private DamageRoll _roll;

    public override void Interrupt() => _slamming = false;

    public override void OnRespawned() => _slamming = false;

    public override bool TryMove(MovementContext ctx, float delta)
    {
        var body = ctx.Body;
        if (ctx.IsSwimming)
        {
            _slamming = false;
            return false;
        }

        if (!_slamming)
        {
            if (body.IsOnFloor() || ctx.Input.Direction.Y < 0.5f || !Input.IsActionJustPressed(InputSetup.Attack))
                return false;
            _slamming = true;
        }
        else if (body.IsOnFloor())
        {
            _slamming = false;
            Land(body);
            return false;
        }

        body.Velocity = new Vector2(0f, FallSpeed);
        return true;
    }

    private void Land(CharacterBody2D body)
    {
        var feet = body.GlobalPosition + new Vector2(0f, 10f);
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = new RectangleShape2D { Size = HitSize },
            Transform = new Transform2D(0f, feet),
            CollisionMask = PhysicsLayers.Enemy | PhysicsLayers.World,
        };
        foreach (var hit in body.GetWorld2D().DirectSpaceState.IntersectShape(query))
        {
            var node = hit["collider"].AsGodotObject();
            if (node is IDamageable target)
                Sounds?.Report(Damage, target.TakeDamage(_roll.Next(Damage, DamageRate), body.GlobalPosition));
            (node as IBreakable)?.Break();
        }
        Splash.Burst(body, Vector2.Up, 20, 70f, new Color(1f, 0.9f, 0.7f, 0.9f), 9f);
    }
}
