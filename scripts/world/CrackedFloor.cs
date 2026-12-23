using Godot;

namespace Fisola;

/// <summary>금 간 바닥. 꼬리 내려찍기로 부수며, 한 번 부서지면 다시 생기지 않는다. 노드 위치가 왼쪽 위 모서리다.</summary>
[Tool]
public partial class CrackedFloor : StaticBody2D, IBreakable
{
    [Export] public Vector2 Size = new(64f, 16f);
    [Export] public Color FloorColor = new(0.62f, 0.52f, 0.42f);

    public override void _Ready()
    {
        CollisionLayer = PhysicsLayers.World;
        RectCollision.Attach(this, Size);
        if (!Engine.IsEditorHint() && GameSession.HasFlag(GameSession.FlagFor(this)))
            QueueFree();
    }

    public void Break()
    {
        GameSession.Raise(GameSession.FlagFor(this));
        if (GetParent() is Node2D parent)
        {
            for (float x = 8f; x < Size.X; x += 16f)
                Splash.Burst(parent, Vector2.Up, 8, 90f, FloorColor, gravity: 400f, spread: 70f, at: GlobalPosition + new Vector2(x, Size.Y / 2f));
        }
        QueueFree();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), FloorColor);
        var crack = FloorColor.Darkened(0.65f);
        for (float x = 0f; x < Size.X; x += 16f)
            DrawPolyline(new[] { new Vector2(x + 3f, 0f), new Vector2(x + 8f, Size.Y * 0.4f), new Vector2(x + 5f, Size.Y * 0.7f), new Vector2(x + 12f, Size.Y) }, crack, 1.5f);
        DrawRect(new Rect2(Vector2.Zero, Size), crack, false, 1f);
    }
}
