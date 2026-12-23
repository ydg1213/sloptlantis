using Godot;

namespace Fisola;

/// <summary>한 점에서 퍼져 나가며 사라지는 빛의 고리. 도트처럼 보이도록 네모로 이어 그린다.</summary>
public partial class ShockRing : Node2D, IResettable
{
    public Color Color { get; set; } = Colors.White;
    public float Radius { get; set; } = 170f;
    public float Duration { get; set; } = 0.55f;

    private float _time;

    public override void _Ready()
    {
        ZIndex = 5;
        AddToGroup(Groups.Resettable);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
        if (_time > Duration)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    public override void _Draw()
    {
        float t = Mathf.Min(_time / Duration, 1f);
        float radius = Radius * (1f - Mathf.Pow(1f - t, 3f));
        float thick = Mathf.Max(2f, 12f * (1f - t));
        int count = Mathf.CeilToInt(Mathf.Tau * radius / 3f);
        for (int i = 0; i < count; i++)
        {
            var at = (Vector2.FromAngle(Mathf.Tau * i / count) * radius / 2f).Round() * 2f;
            DrawRect(new Rect2(at - Vector2.One * thick / 2f, Vector2.One * thick), new Color(Color, 1f - t));
        }
        if (t < 0.35f)
            DrawCircle(Vector2.Zero, 34f * (1f - t / 0.35f), new Color(1f, 1f, 1f, 0.9f));
    }
}
