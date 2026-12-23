using System;
using Godot;

namespace Fisola;

/// <summary>날아가는 물방울 하나. 벽, 적, 장치 가운데 처음 닿은 것에 부딪혀 사라진다.</summary>
public partial class WaterDrop : Area2D
{
    public Vector2 Velocity { get; set; }
    public float Range { get; set; } = 200f;
    public int Damage { get; set; } = 1;
    /// <summary>다칠 수 있는 것에 맞았을 때 피해량과 피해를 줬는지를 알린다.</summary>
    public Action<int, bool> Landed { get; set; }

    private float _travelled;
    private bool _spent;

    public override void _Ready()
    {
        ZIndex = 7;
        CollisionLayer = 0;
        CollisionMask = PhysicsLayers.World | PhysicsLayers.Enemy | PhysicsLayers.Shootable;
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 4f } });
        BodyEntered += body => Hit(body);
        // 물이나 해류 같은 영역은 그냥 지나간다.
        AreaEntered += area =>
        {
            if (area is IShootable)
                Hit(area);
        };
    }

    public override void _PhysicsProcess(double delta)
    {
        var step = Velocity * (float)delta;
        Position += step;
        _travelled += step.Length();
        if (_travelled >= Range)
            QueueFree();
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 5f, new Color(0.35f, 0.7f, 1f, 0.9f));
        DrawCircle(new Vector2(-1.5f, -1.5f), 2f, Colors.White);
    }

    private void Hit(Node2D node)
    {
        if (_spent)
            return;
        _spent = true;
        if (node is IDamageable target)
            Landed?.Invoke(Damage, target.TakeDamage(Damage, GlobalPosition));
        (node as IShootable)?.OnShot();
        QueueFree();
    }
}
