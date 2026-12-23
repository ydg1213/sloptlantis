using Godot;

namespace Fisola;

/// <summary>날아가는 쪽을 가리키는 총알. 벽이나 바닥에 부딪히면 조각나 튄다.</summary>
public partial class BulletShot : EnemyShot
{
    private const float Nose = 7f;
    private const float Tail = 7f;

    public override void _Ready()
    {
        base._Ready();
        Rotation = Velocity.Angle();
    }

    /// <summary>총알은 직접 그린다.</summary>
    protected override Node2D Dress() => null;

    public override void _Draw()
    {
        // 뒤로 끌리는 빛줄기
        for (int i = 0; i < 5; i++)
            DrawRect(new Rect2(-Tail - 4f - i * 4f, -1.5f + i * 0.25f, 4f, 3f - i * 0.5f), new Color(Color, 0.55f - i * 0.1f));
        DrawColoredPolygon(Shape(1.5f), Color.Darkened(0.75f));
        DrawColoredPolygon(Shape(0f), Color);
        DrawRect(new Rect2(-Tail, -3f, 3f, 6f), Color.Darkened(0.4f));
        DrawRect(new Rect2(-Tail + 4f, -2f, Nose, 1.5f), Colors.White);
    }

    protected override void Shatter(bool solid)
    {
        var debris = new BulletDebris { Color = Color, Way = -Velocity.Normalized(), Count = solid ? 9 : 5 };
        debris.Position = Position;
        // 충돌을 처리하는 도중이라 다음 순간에 붙인다.
        GetParent().CallDeferred(Node.MethodName.AddChild, debris);
    }

    /// <summary>뒤는 납작하고 앞은 뾰족한 모양.</summary>
    private static Vector2[] Shape(float grow) => new[]
    {
        new Vector2(-Tail - grow, -3f - grow), new Vector2(2f, -3f - grow), new Vector2(5f + grow * 0.5f, -1.8f - grow * 0.7f), new Vector2(Nose + grow, 0f),
        new Vector2(5f + grow * 0.5f, 1.8f + grow * 0.7f), new Vector2(2f, 3f + grow), new Vector2(-Tail - grow, 3f + grow),
    };
}
