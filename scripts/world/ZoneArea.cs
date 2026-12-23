using Godot;

namespace Fisola;

/// <summary>구역 하나의 범위. 노드 위치가 왼쪽 위 모서리다. 카메라가 이 범위 밖을 비추지 않는다.</summary>
[Tool]
public partial class ZoneArea : Node2D
{
    private Vector2 _size = new(640f, 360f);

    [Export] public Vector2 Size { get => _size; set { _size = value; QueueRedraw(); } }

    /// <summary>세이브 목록 등에 보여 줄 이름.</summary>
    [Export] public string DisplayName { get; set; } = "";

    /// <summary>true면 지도를 사지 않아도 처음부터 볼 수 있다.</summary>
    [Export] public bool MapOpenFromStart { get; set; }
    /// <summary>지도에 그릴 땅. 타일 한 칸은 16이다.</summary>
    [Export] public TileMapLayer Ground { get; set; }
    /// <summary>수면의 전역 Y.</summary>
    [Export] public float SeaLevel { get; set; }

    /// <summary>세이브에 적을 때 쓰는 이름. 구역 장면의 이름이다.</summary>
    public string ZoneId => Owner?.Name ?? Name;

    public Rect2 Bounds => new(GlobalPosition, _size);

    public override void _EnterTree()
    {
        if (!Engine.IsEditorHint())
            AddToGroup(Groups.Zones);
    }

    public override void _Ready()
    {
        if (!Engine.IsEditorHint())
            AddOuterWalls();
    }

    /// <summary>구역 밖으로 빠져나가지 못하게 네 변 바깥에 보이지 않는 벽을 세운다. 나가는 것은 ZonePassage로만 한다.</summary>
    private void AddOuterWalls()
    {
        const float thickness = 64f;
        var body = new StaticBody2D { CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        AddChild(body);
        var wide = new Vector2(_size.X + thickness * 2f, thickness);
        var tall = new Vector2(thickness, _size.Y);
        foreach (var (at, size) in new[]
        {
            (new Vector2(-thickness, -thickness), wide), (new Vector2(-thickness, _size.Y), wide),
            (new Vector2(-thickness, 0f), tall), (new Vector2(_size.X, 0f), tall),
        })
            RectCollision.Attach(body, size).Position += at;
    }

    public override void _Draw()
    {
        if (Engine.IsEditorHint())
            DrawRect(new Rect2(Vector2.Zero, _size), Colors.Yellow, false, 4f);
    }
}
