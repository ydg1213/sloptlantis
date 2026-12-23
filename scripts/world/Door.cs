using Godot;

namespace Fisola;

/// <summary>여닫는 문. 노드 위치가 왼쪽 위 모서리다. 열려 있으면 테두리만 보인다.</summary>
[Tool]
public partial class Door : StaticBody2D
{
    private Vector2 _size = new(16f, 80f);
    private bool _closed;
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

    [Export]
    public bool Closed
    {
        get => _closed;
        set
        {
            _closed = value;
            _shapeNode?.SetDeferred(CollisionShape2D.PropertyName.Disabled, !value);
            QueueRedraw();
        }
    }

    [Export] public Color DoorColor = new(0.85f, 0.45f, 0.55f);

    public override void _Ready()
    {
        _shapeNode = RectCollision.Attach(this, _size);
        _shapeNode.Disabled = !_closed;
    }

    public override void _Draw()
    {
        var rect = new Rect2(Vector2.Zero, _size);
        DrawRect(rect, new Color(DoorColor, _closed ? 0.95f : 0.12f));
        DrawRect(rect, DoorColor, false, 1.5f);
    }
}
