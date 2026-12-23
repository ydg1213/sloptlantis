using Godot;

namespace Fisola;

/// <summary>바닥에 깔린 사슬을 타고 달리는 불룩한 물결. 노드 위치가 사슬이 시작되는 바닥이다.</summary>
public partial class ChainWave : Node2D, IResettable
{
    private const float LinkLength = 7f;
    private const float FadeTime = 0.25f;

    /// <summary>달리는 쪽(1 또는 -1).</summary>
    public float Way { get; set; } = 1f;
    public float Speed { get; set; } = 300f;
    public float Reach { get; set; } = 360f;
    public float Height { get; set; } = 24f;
    public float Width { get; set; } = 30f;
    public int Damage { get; set; } = 1;

    private AnimatedSprite2D _spark;
    private StrikeZone _zone;
    private float _at;
    private float _fading;

    public override void _Ready()
    {
        ZIndex = 4;
        AddToGroup(Groups.Resettable);
        _zone = new StrikeZone { Size = new Vector2(Width - 8f, Height - 4f), Damage = Damage, Live = true };
        AddChild(_zone);
        _spark = EffectArt.Play(this, "spark");
        Place();
    }

    public override void _PhysicsProcess(double delta)
    {
        _at += Speed * (float)delta;
        Place();
        QueueRedraw();
        if (_at < Reach)
            return;
        _zone.Live = false;
        _spark.Visible = false;
        _fading += (float)delta;
        Modulate = new Color(1f, 1f, 1f, 1f - _fading / FadeTime);
        if (_fading >= FadeTime)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    private void Place()
    {
        _zone.Position = new Vector2(Way * _at, -Height / 2f);
        _spark.Position = new Vector2(Way * _at, -Height);
    }

    public override void _Draw()
    {
        float length = Mathf.Min(_at + Width, Reach);
        for (int i = 0; i * LinkLength < length; i++)
        {
            float x = i * LinkLength;
            float near = Mathf.Clamp(1f - Mathf.Abs(x - _at) / (Width * 0.7f), 0f, 1f);
            var at = new Vector2(Way * x, -3f - Mathf.Round(Height * Mathf.SmoothStep(0f, 1f, near)));
            var link = EffectArt.Frames.GetFrameTexture("chain", i % 2);
            var size = link.GetSize() * EffectArt.Scale;
            // 물결을 타고 오르내리는 쪽으로 고리가 기운다.
            float slope = near <= 0f ? 0f : Mathf.Sign(_at - x) * Way * 0.8f * Mathf.Sin(near * Mathf.Pi);
            DrawSetTransform(at, -slope);
            DrawTextureRect(link, new Rect2(-size / 2f, size), false, Colors.White.Lerp(new Color(1.2f, 1.5f, 1.7f), near));
        }
        DrawSetTransform(Vector2.Zero);
    }
}
