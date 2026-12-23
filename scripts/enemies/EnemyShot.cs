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

    /// <summary>그림에 그려진 방울의 반지름.</summary>
    private const float ArtRadius = 5.5f;

    private Node2D _art;

    public override void _Ready()
    {
        ZIndex = 7;
        AddToGroup(Groups.Resettable);
        CollisionLayer = 0;
        CollisionMask = PhysicsLayers.World | PhysicsLayers.Player;
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = Radius } });
        BodyEntered += Hit;
        _art = Dress();
        if (_art == null)
            return;
        _art.Rotation = Velocity.Angle();
        AddChild(_art);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Velocity += new Vector2(0f, Gravity * dt);
        Position += Velocity * dt;
        if (_art != null)
            _art.Rotation = Velocity.Angle();
        LifeTime -= dt;
        if (LifeTime <= 0f)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    /// <summary>겉모습을 붙인다. 날아가는 쪽을 가리키게 돌려 준다.</summary>
    protected virtual Node2D Dress()
    {
        var art = new Node2D { Scale = Vector2.One * Radius / ArtRadius };
        EffectArt.Play(art, "shot_body").Modulate = Color.Lightened(0.2f);
        EffectArt.Play(art, "shot_gleam");
        return art;
    }

    private void Hit(Node2D body)
    {
        (body as IDamageable)?.TakeDamage(Damage, GlobalPosition);
        Shatter(body is not IDamageable);
        QueueFree();
    }

    /// <summary>부딪혀 사라지는 순간의 모습. solid는 벽이나 바닥에 부딪혔는지다.</summary>
    protected virtual void Shatter(bool solid) => EffectArt.Leave(this, "burst_body", GlobalPosition, Color.Lightened(0.2f), 0.5f + Radius / 12f);
}
