using Godot;

namespace Fisola;

/// <summary>적이 쏜 탄 하나. 벽이나 플레이어에 닿으면 사라지고, 플레이어가 부활해도 사라진다.</summary>
public partial class EnemyShot : Area2D, IResettable
{
    public Vector2 Velocity { get; set; }
    public new float Gravity { get; set; }
    public float Radius { get; set; } = 4f;
    public int Damage { get; set; } = 1;
    public Color Color { get; set; } = Colors.Purple;
    public float LifeTime { get; set; } = 4f;

    public override void _Ready()
    {
        ZIndex = 7;
        AddToGroup(Groups.Resettable);
        CollisionLayer = 0;
        CollisionMask = PhysicsLayers.World | PhysicsLayers.Player;
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = Radius } });
        BodyEntered += Hit;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Velocity += new Vector2(0f, Gravity * dt);
        Position += Velocity * dt;
        LifeTime -= dt;
        if (LifeTime <= 0f)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, Radius + 1.5f, Color.Darkened(0.6f));
        DrawCircle(Vector2.Zero, Radius, Color);
        DrawCircle(new Vector2(-Radius, -Radius) * 0.3f, Radius * 0.35f, Colors.White);
    }

    private void Hit(Node2D body)
    {
        (body as IDamageable)?.TakeDamage(Damage, GlobalPosition);
        Shatter(body is not IDamageable);
        QueueFree();
    }

    /// <summary>부딪혀 사라지는 순간의 모습. solid는 벽이나 바닥에 부딪혔는지다.</summary>
    protected virtual void Shatter(bool solid) { }
}
