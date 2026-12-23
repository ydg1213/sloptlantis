using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>곧게 날아가며 지나는 적을 모두 꿰뚫는 파동. 벽에 닿으면 사라지고, 스위치는 누르지 못한다.</summary>
public partial class LanceWave : Node2D
{
    public Vector2 Direction { get; set; } = Vector2.Right;
    public int Damage { get; set; } = 1;
    public Texture2D Texture { get; set; }
    public float Speed { get; set; } = 360f;
    public float Range { get; set; } = 130f;
    public float Radius { get; set; } = 9f;

    private readonly HashSet<IAfflictable> _pierced = new();
    private float _travelled;

    public override void _Ready()
    {
        ZIndex = 7;
        Rotation = Direction.Angle();
        AddChild(new Sprite2D { Texture = Texture, Scale = Vector2.One * 0.25f, TextureFilter = TextureFilterEnum.Nearest });
    }

    public override void _PhysicsProcess(double delta)
    {
        var step = Direction * Speed * (float)delta;
        var wall = PhysicsRayQueryParameters2D.Create(GlobalPosition, GlobalPosition + step, PhysicsLayers.World);
        _travelled += step.Length();
        if (_travelled >= Range || GetWorld2D().DirectSpaceState.IntersectRay(wall).Count > 0)
        {
            QueueFree();
            return;
        }
        Position += step;
        Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, (Range - _travelled) / 40f));
        foreach (var target in Blast.Around(this, GlobalPosition, Radius))
        {
            if (_pierced.Add(target))
                target.Afflict(Damage, GlobalPosition);
        }
    }
}
