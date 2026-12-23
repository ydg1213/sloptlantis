using Godot;

namespace Fisola;

/// <summary>
/// 물 영역. 노드 위치가 왼쪽 위 모서리이고, 위쪽 변이 수면이다.
/// 들어오고 나가는 대상 중 IWaterContact를 구현한 것(플레이어, 적)에게만 알린다.
/// </summary>
[Tool]
public partial class WaterZone : Area2D, IWaterVolume
{
    private Vector2 _size = new(200f, 120f);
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

    [Export] public Color WaterColor = new(0.18f, 0.42f, 0.85f, 0.45f);
    [Export] public Color SurfaceColor = new(0.7f, 0.9f, 1f, 0.9f);

    /// <summary>그리는 순서. 땅 타일보다 작게 두면 땅에 가려진 물은 보이지 않는다.</summary>
    [Export] public int DrawOrder = 5;

    public float SurfaceY => GlobalPosition.Y;

    public override void _Ready()
    {
        ZIndex = DrawOrder;
        _shapeNode = RectCollision.Attach(this, _size);

        if (Engine.IsEditorHint())
            return;

        CollisionMask = PhysicsLayers.Bodies;
        BodyEntered += body => (body as IWaterContact)?.OnWaterEntered(this);
        BodyExited += body => (body as IWaterContact)?.OnWaterExited(this);
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, _size), WaterColor);
        DrawLine(Vector2.Zero, new Vector2(_size.X, 0f), SurfaceColor, 2f);
    }
}
