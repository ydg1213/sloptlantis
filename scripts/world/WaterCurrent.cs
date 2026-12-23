using Godot;

namespace Fisola;

/// <summary>강한 해류. ICurrentRider를 Flow의 속도로 떠민다. 헤엄보다 빨라서 수류 대시 없이는 거슬러 갈 수 없다. 노드 위치가 왼쪽 위 모서리다.</summary>
[Tool]
public partial class WaterCurrent : Area2D
{
    [Export] public Vector2 Size = new(64f, 64f);
    [Export] public Vector2 Flow = new(-260f, 0f);
    [Export] public Color LineColor = new(0.8f, 0.97f, 1f, 0.75f);

    private float _time;

    public override void _Ready()
    {
        ZIndex = 4;
        RectCollision.Attach(this, Size);
        if (Engine.IsEditorHint())
            return;
        CollisionMask = PhysicsLayers.Player;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Engine.IsEditorHint() || !HasOverlappingBodies())
            return;
        foreach (var body in GetOverlappingBodies())
            (body as ICurrentRider)?.Push(Flow);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(LineColor, 0.12f));
        var along = Flow.Normalized();
        bool sideways = Mathf.Abs(along.X) > 0.5f;
        float length = sideways ? Size.X : Size.Y;
        float width = sideways ? Size.Y : Size.X;
        for (int i = 0; i < 9; i++)
        {
            float at = Mathf.PosMod(_time * Flow.Length() * 0.6f + i * 37f, length + 24f) - 24f;
            float from = Mathf.Clamp(at, 0f, length), to = Mathf.Clamp(at + 24f, 0f, length);
            float across = (i + 0.5f) * width / 9f;
            if ((sideways ? along.X : along.Y) < 0f)
                (from, to) = (length - from, length - to);
            DrawLine(sideways ? new Vector2(from, across) : new Vector2(across, from), sideways ? new Vector2(to, across) : new Vector2(across, to), LineColor, 1.5f);
        }
    }
}
