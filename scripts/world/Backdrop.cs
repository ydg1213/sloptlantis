using Godot;

namespace Fisola;

/// <summary>
/// 지역 하나의 배경. 노드 위치가 왼쪽 위 모서리이고 Size 안에만 그린다.
/// 그림을 가로로 이어 그리며, 카메라가 움직이면 천천히 따라온다. 영역이 그림보다 높으면
/// 위쪽 끝에서는 그림의 위가, 아래쪽 끝에서는 그림의 아래가 보이도록 위아래로도 천천히 움직인다.
/// </summary>
[Tool]
public partial class Backdrop : Node2D
{
    private Vector2 _size = new(640f, 360f);
    private Texture2D _texture;
    private Vector2 _scroll;

    [Export] public Vector2 Size { get => _size; set { _size = value; QueueRedraw(); } }
    [Export] public Texture2D Texture { get => _texture; set { _texture = value; QueueRedraw(); } }
    /// <summary>카메라 이동에 대한 배경의 따라오는 정도. 0이면 땅에 붙고 1이면 화면에 붙는다.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float Follow = 0.6f;
    /// <summary>그림 한 장의 높이(월드 단위). 화면에 보이는 높이보다 커야 한다.</summary>
    [Export] public float PictureHeight = 440f;

    private float DrawnHeight => Mathf.Min(PictureHeight, _size.Y);

    public override void _Ready() => ZIndex = -20;

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint())
            return;
        var camera = GetViewport().GetCamera2D();
        if (camera == null)
            return;
        var center = camera.GetScreenCenterPosition() - GlobalPosition;
        float view = GetViewportRect().Size.Y / camera.Zoom.Y;
        float way = Mathf.Max(1f, _size.Y - view);
        var scroll = new Vector2(center.X * Follow, Mathf.Clamp((center.Y - view / 2f) / way, 0f, 1f) * (_size.Y - DrawnHeight));
        if (scroll.IsEqualApprox(_scroll))
            return;
        _scroll = scroll;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_texture == null || _size.Y <= 0f)
            return;

        float scale = DrawnHeight / _texture.GetHeight();
        float tile = _texture.GetWidth() * scale;
        for (float x = _scroll.X - Mathf.Ceil(_scroll.X / tile) * tile; x < _size.X; x += tile)
        {
            float left = Mathf.Max(x, 0f);
            float right = Mathf.Min(x + tile, _size.X);
            if (right <= left)
                continue;
            var source = new Rect2((left - x) / scale, 0f, (right - left) / scale, _texture.GetHeight());
            DrawTextureRectRegion(_texture, new Rect2(left, _scroll.Y, right - left, DrawnHeight), source);
        }
    }
}
