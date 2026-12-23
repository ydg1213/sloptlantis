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
        var ice = EffectArt.Frames.GetFrameTexture("iceberg", 0);
        var size = Vector2.One * Radius * 2.25f;
        DrawTextureRect(ice, new Rect2(-size / 2f, size), false);
    }
}
