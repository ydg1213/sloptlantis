using Godot;

namespace Fisola;

/// <summary>
/// 숨구멍. 물속의 공기 주머니로, 닿아 있는 동안 IBreather의 호흡이 가득 찬다. 부활 지점은 아니다.
/// </summary>
[Tool]
public partial class BreathHole : Area2D
{
    private float _radius = 14f;
    private CircleShape2D _circle;

    [Export]
    public float Radius
    {
        get => _radius;
        set
        {
            _radius = value;
            if (_circle != null)
                _circle.Radius = value;
            QueueRedraw();
        }
    }

    [Export] public Color BubbleColor = new(0.85f, 0.97f, 1f, 0.8f);

    public override void _Ready()
    {
        ZIndex = 6;
        _circle = new CircleShape2D { Radius = _radius };
        AddChild(new CollisionShape2D { Shape = _circle });

        if (Engine.IsEditorHint())
            return;

        CollisionMask = PhysicsLayers.Player;
        BodyEntered += body => (body as IBreather)?.AddAirSource();
        BodyExited += body => (body as IBreather)?.RemoveAirSource();
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, _radius, new Color(BubbleColor, 0.25f));
        DrawArc(Vector2.Zero, _radius, 0f, Mathf.Tau, 24, BubbleColor, 1.5f);
        DrawCircle(new Vector2(-_radius * 0.35f, -_radius * 0.35f), _radius * 0.2f, BubbleColor);
    }
}
