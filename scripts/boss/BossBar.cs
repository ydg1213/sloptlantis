using Godot;

namespace Fisola;

/// <summary>화면 위쪽의 보스 이름과 체력 막대. 맞으면 뒤쪽의 밝은 막대가 천천히 따라 줄어든다.</summary>
public partial class BossBar : Control
{
    [Export] public Color FillColor = new(0.35f, 0.75f, 1f);
    [Export] public Color TrailColor = new(1f, 0.95f, 0.8f);
    [Export] public Color BackColor = new(0.04f, 0.05f, 0.12f, 0.85f);
    [Export] public Label NameLabel { get; set; }

    private IReadOnlyHealth _health;
    private float _trail = 1f;

    private float Ratio => _health == null || _health.Max <= 0 ? 0f : _health.Current / (float)_health.Max;

    public void Show(string title, IReadOnlyHealth health)
    {
        NameLabel.Text = title;
        _health = health;
        _trail = 1f;
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        _trail = Mathf.Max(Ratio, Mathf.MoveToward(_trail, Ratio, 0.4f * (float)delta));
        QueueRedraw();
    }

    public override void _Draw()
    {
        var box = new Rect2(Vector2.Zero, Size);
        DrawRect(box.Grow(2f), BackColor);
        DrawRect(new Rect2(Vector2.Zero, new Vector2(Size.X * _trail, Size.Y)), TrailColor);
        DrawRect(new Rect2(Vector2.Zero, new Vector2(Size.X * Ratio, Size.Y)), FillColor);
    }
}
