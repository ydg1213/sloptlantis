using Godot;

namespace Fisola;

/// <summary>
/// 하트 체력 표시. 체력 2가 하트 1칸이며, 홀수면 마지막 하트를 반만 채운다. 글자나 숫자는 쓰지 않는다.
/// 나중에 하트 이미지가 생기면 이 그리기 코드를 텍스처로 바꾼다.
/// </summary>
public partial class HealthBar : Control
{
    [Export] public Color FullColor = new(1f, 0.4f, 0.5f);
    [Export] public Color EmptyColor = new(0f, 0f, 0f, 0.45f);
    [Export] public float HeartSize = 12f;
    [Export] public float Spacing = 3f;

    private int _health = 6;
    private int _maxHealth = 6;

    public void SetHealth(int health, int maxHealth)
    {
        if (health == _health && maxHealth == _maxHealth)
            return;
        _health = health;
        _maxHealth = maxHealth;
        QueueRedraw();
    }

    public override void _Draw()
    {
        int hearts = (_maxHealth + 1) / 2;
        for (int i = 0; i < hearts; i++)
        {
            var origin = new Vector2(i * (HeartSize + Spacing), 0f);
            int filled = Mathf.Clamp(_health - i * 2, 0, 2);
            DrawHeart(origin, EmptyColor, false);
            if (filled == 2)
                DrawHeart(origin, FullColor, false);
            else if (filled == 1)
                DrawHeart(origin, FullColor, true);
        }
    }

    private void DrawHeart(Vector2 o, Color color, bool leftHalfOnly)
    {
        float s = HeartSize;
        float r = s * 0.29f;
        var leftCenter = o + new Vector2(r, r + s * 0.05f);
        var rightCenter = o + new Vector2(s - r, r + s * 0.05f);
        float midY = o.Y + r * 1.4f;
        var tip = o + new Vector2(s / 2f, s);

        DrawCircle(leftCenter, r, color);
        if (leftHalfOnly)
        {
            DrawColoredPolygon(new[] { new Vector2(o.X, midY), new Vector2(o.X + s / 2f, midY), tip }, color);
            DrawRect(new Rect2(o.X + r, o.Y + s * 0.05f, s / 2f - r, r * 1.4f), color);
            return;
        }

        DrawCircle(rightCenter, r, color);
        DrawColoredPolygon(new[] { new Vector2(o.X, midY), new Vector2(o.X + s, midY), tip }, color);
        DrawRect(new Rect2(o.X + r, o.Y + s * 0.05f, s - 2f * r, r * 1.4f), color);
    }
}
