using Godot;

namespace Fisola;

/// <summary>보스와 나눠 쓰는 숨구멍. 얼음으로 막히면 다시 열릴 때까지 숨을 쉴 수 없다.</summary>
public partial class SharedAir : Node2D
{
    [Export] public float Radius = 18f;

    public bool Covered { get; private set; }

    private BreathHole _hole;

    public override void _Ready()
    {
        ZIndex = 1;
        _hole = new BreathHole { Radius = Radius };
        AddChild(_hole);
    }

    public void SetCovered(bool covered)
    {
        Covered = covered;
        _hole.Visible = !covered;
        // 안에 있던 플레이어도 그 순간 숨을 못 쉬게 된다.
        _hole.SetDeferred(Area2D.PropertyName.Monitoring, !covered);
        QueueRedraw();
        if (covered)
            Splash.Burst(this, Vector2.Up, 30, 120f, new Color(0.8f, 0.95f, 1f), 0f, 60f, 180f);
    }

    public override void _Draw()
    {
        if (!Covered)
            return;
        // 2픽셀 도트로 그린 얼음 덩어리
        for (float y = -Radius; y < Radius; y += 2f)
        {
            float half = Mathf.Round(Mathf.Sqrt(Radius * Radius - y * y) / 2f + Mathf.Sin(y * 1.7f)) * 2f;
            for (float x = -half; x < half; x += 2f)
            {
                bool edge = x < -half + 2f || x >= half - 2f || y < -Radius + 2f || y >= Radius - 2f;
                bool shine = Mathf.PosMod(x + y, 18f) < 4f;
                DrawRect(new Rect2(x, y, 2f, 2f), edge ? new Color(0.16f, 0.24f, 0.42f) : shine ? new Color(0.93f, 0.99f, 1f) : new Color(0.55f, 0.78f, 0.93f));
            }
        }
    }
}
