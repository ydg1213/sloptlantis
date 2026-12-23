using Godot;

namespace Fisola;

/// <summary>
/// 구역 하나의 지도 그림. 땅과 물의 구조를 그리고, 가 본 곳은 밝게, 아직 안 가 본 곳은 어둡게 보여 준다.
/// 그 위에 플레이어, 세이브 포인트, 보스방, 수집요소를 표시한다. 무엇을 보여 줄지는 지도 화면이 정해 준다.
/// </summary>
public partial class MapView : Control
{
    [Signal] public delegate void SavePointClickedEventHandler(SavePoint point);

    [Export] public Color LandColor = new(0.62f, 0.47f, 0.36f);
    [Export] public Color RockColor = new(0.33f, 0.36f, 0.58f);
    [Export] public Color SkyColor = new(0.62f, 0.82f, 0.95f);
    [Export] public Color SeaColor = new(0.16f, 0.42f, 0.72f);
    /// <summary>안 가 본 곳의 밝기.</summary>
    [Export] public float UnseenBrightness = 0.3f;
    [Export] public Color SaveColor = new(0.5f, 1f, 1f);
    [Export] public Color BossColor = new(1f, 0.35f, 0.45f);
    [Export] public Color ItemColor = new(1f, 0.85f, 0.35f);

    private ZoneSurvey _zone;
    private ImageTexture _texture;
    private Vector2? _player;
    private SavePoint _selected;
    private bool _showItems;
    private float _time;

    public void ShowZone(ZoneSurvey zone, Vector2? player, bool showItems)
    {
        _zone = zone;
        _player = player;
        _showItems = showItems;
        _texture = zone == null ? null : ImageTexture.CreateFromImage(Paint(zone));
        QueueRedraw();
    }

    public void Select(SavePoint point)
    {
        _selected = point;
        QueueRedraw();
    }

    public override void _Ready() => TextureFilter = TextureFilterEnum.Nearest;

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || _zone == null)
            return;
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (_zone == null || @event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
            return;
        foreach (var point in _zone.SavePoints)
        {
            if (!point.IsVisited || ToView(point.GlobalPosition).DistanceTo(click.Position) > 10f)
                continue;
            AcceptEvent();
            EmitSignal(SignalName.SavePointClicked, point);
            return;
        }
    }

    public override void _Draw()
    {
        if (_zone == null)
            return;
        var area = PictureArea();
        DrawTextureRect(_texture, area, false);
        DrawRect(area, new Color(1f, 1f, 1f, 0.5f), false, 1f);

        foreach (var room in _zone.BossRooms)
        {
            var center = room.GlobalPosition + room.Size / 2f;
            if (IsSeen(center))
                DrawBoss(ToView(center), room.IsCleared);
        }
        if (_showItems)
        {
            foreach (var item in _zone.Collectibles)
            {
                if (!item.IsCollected)
                    DrawDiamond(ToView(item.Position), 4f, ItemColor);
            }
        }
        foreach (var point in _zone.SavePoints)
        {
            var at = ToView(point.GlobalPosition + new Vector2(0f, -16f));
            if (point.IsVisited)
                DrawMark(at, SaveColor);
            else if (IsSeen(point.GlobalPosition))
                DrawMark(at, new Color(0.65f, 0.65f, 0.7f));
            if (point == _selected)
                DrawArc(at, 8f + Mathf.Sin(_time * 6f), 0f, Mathf.Tau, 24, Colors.White, 1.5f);
        }
        if (_player is { } player && Mathf.PosMod(_time, 0.8f) < 0.55f)
        {
            DrawCircle(ToView(player), 4f, Colors.Black);
            DrawCircle(ToView(player), 3f, new Color(1f, 0.45f, 0.75f));
        }
    }

    private void DrawMark(Vector2 at, Color color)
    {
        DrawRect(new Rect2(at - new Vector2(3.5f, 5f), new Vector2(7f, 10f)), Colors.Black);
        DrawRect(new Rect2(at - new Vector2(2.5f, 4f), new Vector2(5f, 8f)), color);
    }

    private void DrawDiamond(Vector2 at, float size, Color color)
    {
        Vector2[] Shape(float r) => new[] { at + new Vector2(0f, -r), at + new Vector2(r, 0f), at + new Vector2(0f, r), at + new Vector2(-r, 0f) };
        DrawColoredPolygon(Shape(size + 1.5f), Colors.Black);
        DrawColoredPolygon(Shape(size), color);
    }

    private void DrawBoss(Vector2 at, bool cleared)
    {
        var color = cleared ? new Color(0.6f, 0.6f, 0.6f) : BossColor;
        foreach (var (width, tint) in new[] { (5f, Colors.Black), (2.5f, color) })
        {
            DrawLine(at + new Vector2(-4f, -4f), at + new Vector2(4f, 4f), tint, width);
            DrawLine(at + new Vector2(-4f, 4f), at + new Vector2(4f, -4f), tint, width);
        }
    }

    private Image Paint(ZoneSurvey zone)
    {
        var terrain = zone.Terrain;
        var image = Image.CreateEmpty(terrain.Width, terrain.Height, false, Image.Format.Rgb8);
        for (int x = 0; x < terrain.Width; x++)
        {
            for (int y = 0; y < terrain.Height; y++)
            {
                bool seen = zone.IsSeen(terrain.CellOf(x, y));
                bool rock = terrain.IsSolid(x, y) || (!seen && terrain.IsSecret(x, y));
                bool sea = y >= terrain.SeaRow;
                var color = rock ? (sea ? RockColor : LandColor) : sea ? SeaColor : SkyColor;
                image.SetPixel(x, y, seen ? color : color.Darkened(1f - UnseenBrightness));
            }
        }
        return image;
    }

    private bool IsSeen(Vector2 globalPosition)
    {
        var tile = (Vector2I)((globalPosition - _zone.Area.Bounds.Position) / ZoneTerrain.TileSize).Floor();
        return _zone.Terrain.Contains(tile) && _zone.IsSeen(_zone.Terrain.CellOf(tile.X, tile.Y));
    }

    private Rect2 PictureArea()
    {
        var tiles = new Vector2(_zone.Terrain.Width, _zone.Terrain.Height);
        float scale = Mathf.Min(Size.X / tiles.X, Size.Y / tiles.Y);
        return new Rect2((Size - tiles * scale) / 2f, tiles * scale);
    }

    private Vector2 ToView(Vector2 globalPosition)
    {
        var area = PictureArea();
        var bounds = _zone.Area.Bounds;
        return area.Position + (globalPosition - bounds.Position) / bounds.Size * area.Size;
    }
}
