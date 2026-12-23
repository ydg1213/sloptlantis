using Godot;

namespace Fisola;

/// <summary>싸움터를 덮는 눈보라. Falling을 끄면 바람이 멎고 옅어진다. 노드 위치가 왼쪽 위 모서리다.</summary>
public partial class SnowVeil : Node2D, IResettable
{
    private const int Flakes = 230;

    public Vector2 Area { get; set; } = new(480f, 192f);
    public bool Falling { get; set; } = true;

    private float _strength;
    private float _drift;
    private bool _stopping;

    public override void _Ready()
    {
        ZIndex = 5;
        AddToGroup(Groups.Resettable);
    }

    /// <summary>멎은 뒤 사라진다.</summary>
    public void Stop()
    {
        Falling = false;
        _stopping = true;
    }

    public void ResetState() => QueueFree();

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _strength = Mathf.MoveToward(_strength, Falling ? 1f : 0f, dt * 2.5f);
        _drift += dt * (0.15f + _strength);
        QueueRedraw();
        if (_stopping && _strength <= 0f)
            QueueFree();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Area), new Color(0.86f, 0.94f, 1f, 0.2f * _strength));
        for (int i = 0; i < Flakes; i++)
        {
            float seed = Mathf.PosMod(i * 0.6180339f, 1f);
            float speed = 260f + seed * 240f;
            float x = Mathf.PosMod(i * 73.7f - _drift * speed, Area.X);
            float y = Mathf.PosMod(i * 41.3f + _drift * speed * 0.35f, Area.Y);
            float length = 2f + (4f + seed * 9f) * _strength;
            DrawRect(new Rect2(Mathf.Round(x), Mathf.Round(y), Mathf.Min(length, Area.X - x), seed > 0.6f ? 2f : 1f), new Color(1f, 1f, 1f, 0.25f + 0.55f * _strength));
        }
    }
}
