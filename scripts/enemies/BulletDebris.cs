using Godot;

namespace Fisola;

/// <summary>총알이 깨진 자리의 번쩍임과, 돌면서 떨어지는 조각들.</summary>
public partial class BulletDebris : Node2D
{
    public Color Color { get; set; } = Colors.White;
    /// <summary>조각이 주로 튀는 쪽.</summary>
    public Vector2 Way { get; set; } = Vector2.Up;
    public int Count { get; set; } = 9;

    private const float LifeTime = 0.5f;
    private const float FlashTime = 0.09f;
    private const float Fall = 520f;

    private Vector2[] _speeds;
    private float[] _spins;
    private float _time;

    public override void _Ready()
    {
        ZIndex = 7;
        _speeds = new Vector2[Count];
        _spins = new float[Count];
        for (int i = 0; i < Count; i++)
        {
            _speeds[i] = Way.Rotated((float)GD.RandRange(-1.2, 1.2)) * (float)GD.RandRange(50.0, 170.0) + new Vector2(0f, -40f);
            _spins[i] = (float)GD.RandRange(-18.0, 18.0);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        if (_time > LifeTime)
            QueueFree();
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_time < FlashTime)
        {
            float size = 11f * (1f - _time / FlashTime * 0.5f);
            DrawColoredPolygon(new[] { new Vector2(-size, 0f), new Vector2(-2f, -2f), new Vector2(0f, -size), new Vector2(2f, -2f), new Vector2(size, 0f), new Vector2(2f, 2f), new Vector2(0f, size), new Vector2(-2f, 2f) }, Colors.White);
        }
        float left = 1f - _time / LifeTime;
        for (int i = 0; i < Count; i++)
        {
            var at = _speeds[i] * _time + new Vector2(0f, Fall * _time * _time / 2f);
            float size = (i % 3 + 2f) * Mathf.Sqrt(Mathf.Max(0f, left));
            DrawSetTransform(at, _spins[i] * _time);
            DrawColoredPolygon(new[] { new Vector2(-size, size * 0.6f), new Vector2(0f, -size), new Vector2(size, size * 0.4f) }, i % 3 == 0 ? Colors.White : i % 3 == 1 ? Color : Color.Darkened(0.45f));
        }
        DrawSetTransform(Vector2.Zero);
    }
}
