using Godot;

namespace Fisola;

/// <summary>
/// 그림이 아직 없는 것을 대신하는 네모. 노드 위치가 바닥 중앙이다.
/// 그림이 생기면 이 노드를 Sprite2D로 바꾸면 된다.
/// </summary>
[Tool]
public partial class PlaceholderBox : Node2D
{
    private const int FontPixels = 32;

    private Vector2 _size = new(16f, 16f);
    private Color _color = Colors.Orange;
    private string _label = "";

    [Export] public Vector2 Size { get => _size; set { _size = value; QueueRedraw(); } }
    [Export] public Color Color { get => _color; set { _color = value; QueueRedraw(); } }
    [Export] public string Label { get => _label; set { _label = value; QueueRedraw(); } }
    /// <summary>이름 글자의 높이(월드 단위).</summary>
    [Export] public float LabelHeight = 7f;

    public override void _Draw()
    {
        var rect = new Rect2(-_size.X / 2f, -_size.Y, _size);
        DrawRect(rect, new Color(_color, 0.85f));
        DrawRect(rect, _color.Darkened(0.5f), false, 1.5f);
        if (string.IsNullOrEmpty(_label))
            return;

        // 크게 그린 글자를 줄여서 확대된 화면에서도 또렷하게 보이게 한다.
        var font = ThemeDB.FallbackFont;
        float scale = LabelHeight / FontPixels;
        float width = font.GetStringSize(_label, HorizontalAlignment.Left, -1, FontPixels).X;
        DrawSetTransform(new Vector2(-width * scale / 2f, -_size.Y - 3f), 0f, Vector2.One * scale);
        DrawStringOutline(font, Vector2.Zero, _label, HorizontalAlignment.Left, -1, FontPixels, 10, Colors.Black);
        DrawString(font, Vector2.Zero, _label, HorizontalAlignment.Left, -1, FontPixels, Colors.White);
    }
}
