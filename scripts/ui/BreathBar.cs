using Godot;

namespace Fisola;

/// <summary>
/// 호흡 게이지. 글자나 숫자 없이 막대 하나로만 보여 준다.
/// </summary>
public partial class BreathBar : Control
{
    [Export] public Color BackColor = new(0f, 0f, 0f, 0.55f);
    [Export] public Color FullColor = new(0.55f, 0.85f, 1f);
    [Export] public Color LowColor = new(1f, 0.35f, 0.35f);
    [Export] public float LowThreshold = 0.25f;

    private float _ratio = 1f;

    public float Ratio
    {
        get => _ratio;
        set
        {
            _ratio = Mathf.Clamp(value, 0f, 1f);
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var full = new Rect2(Vector2.Zero, Size);
        DrawRect(full, BackColor);

        var color = _ratio < LowThreshold ? LowColor : FullColor;
        var inner = full.Grow(-1f);
        DrawRect(new Rect2(inner.Position, new Vector2(inner.Size.X * _ratio, inner.Size.Y)), color);
    }
}
