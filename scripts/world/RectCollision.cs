using Godot;

namespace Fisola;

/// <summary>
/// 왼쪽 위 모서리를 기준으로 한 사각형 충돌 모양을 만들고 크기를 맞춘다.
/// 지형, 물, 가시가 같은 코드를 반복하지 않도록 모았다.
/// </summary>
public static class RectCollision
{
    public static CollisionShape2D Attach(Node parent, Vector2 size)
    {
        var node = new CollisionShape2D { Shape = new RectangleShape2D() };
        parent.AddChild(node);
        Resize(node, size);
        return node;
    }

    public static void Resize(CollisionShape2D node, Vector2 size)
    {
        if (node?.Shape is not RectangleShape2D rect)
            return;
        rect.Size = size;
        node.Position = size / 2f;
    }
}
