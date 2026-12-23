using Godot;

namespace Fisola;

/// <summary>한 번 쓰면 터지는 숨구멍. 닿으면 호흡이 가득 차고 잠시 뒤 사라진다. 플레이어가 부활해도 사라진다.</summary>
public partial class SingleBreathHole : Node2D, IResettable
{
    [Export] public float Radius = 18f;
    /// <summary>닿은 뒤 터지기까지의 시간(초).</summary>
    [Export] public float UseTime = 0.8f;
    [Export] public Color BubbleColor = new(1f, 0.95f, 0.65f, 0.9f);

    private BreathHole _hole;
    private float _time;
    private float _usedAt = -1f;

    public override void _Ready()
    {
        AddToGroup(Groups.Resettable);
        _hole = new BreathHole { Radius = Radius, BubbleColor = BubbleColor };
        AddChild(_hole);
        _hole.BodyEntered += body =>
        {
            if (body is IBreather && _usedAt < 0f)
                _usedAt = _time;
        };
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        float pulse = _usedAt < 0f ? 1f + 0.06f * Mathf.Sin(_time * 5f) : 1f + 0.5f * (_time - _usedAt) / UseTime;
        _hole.Scale = Vector2.One * Mathf.Min(pulse, 0.3f + _time * 4f);
        if (_usedAt < 0f || _time - _usedAt < UseTime)
            return;
        Splash.Burst(GetParent<Node2D>(), Vector2.Up, 24, 90f, BubbleColor, 0f, -40f, 180f, GlobalPosition);
        QueueFree();
    }

    public void ResetState() => QueueFree();
}
