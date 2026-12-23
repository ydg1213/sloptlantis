using Godot;

namespace Fisola;

/// <summary>
/// 임시 지형 블록. 노드 위치가 왼쪽 위 모서리다. 타일맵을 쓰기 전까지 시험 방을 만드는 데 쓴다.
/// </summary>
[Tool]
public partial class Platform : StaticBody2D
{
    private Vector2 _size = new(200f, 40f);
    private CollisionShape2D _shapeNode;

    [Export]
    public Vector2 Size
    {
        get => _size;
        set
        {
            _size = value;
            RectCollision.Resize(_shapeNode, value);
            QueueRedraw();
        }
    }

    [Export] public Color FillColor = new(0.36f, 0.3f, 0.26f);
    [Export] public Color TopColor = new(0.45f, 0.62f, 0.32f);

    public override void _Ready() => _shapeNode = RectCollision.Attach(this, _size);

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, _size), FillColor);
        DrawRect(new Rect2(Vector2.Zero, new Vector2(_size.X, Mathf.Min(4f, _size.Y))), TopColor);
    }
}
