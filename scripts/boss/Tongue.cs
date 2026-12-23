using Godot;

namespace Fisola;

/// <summary>뻗었다가 돌아가는 혀. 노드 위치가 입이고 오른쪽으로 뻗는다. 방향은 Rotation으로 정한다.</summary>
public partial class Tongue : Node2D, IResettable
{
    /// <summary>오른쪽 끝에 둥근 혀끝이 있는 그림.</summary>
    public Texture2D Art { get; set; }
    public float Reach { get; set; } = 190f;
    public float OutTime { get; set; } = 0.12f;
    public float HoldTime { get; set; } = 0.1f;
    public float BackTime { get; set; } = 0.2f;
    public float Thickness { get; set; } = 12f;
    /// <summary>그림에서 늘어나지 않는 혀끝의 너비(픽셀).</summary>
    public float TipPixels { get; set; } = 28f;
    public int Damage { get; set; } = 1;

    private StrikeZone _zone;
    private float _time;
    private float _length;

    public override void _Ready()
    {
        ZIndex = 3;
        AddToGroup(Groups.Resettable);
        _zone = new StrikeZone { Size = new Vector2(2f, Thickness), Damage = Damage };
        AddChild(_zone);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        float back = _time - OutTime - HoldTime;
        float t = back < 0f ? Mathf.Min(1f, _time / OutTime) : 1f - back / BackTime;
        _length = Reach * Mathf.Max(0f, t);
        // 되돌아가는 혀에는 맞지 않는다.
        _zone.Live = back < 0f;
        _zone.Size = new Vector2(Mathf.Max(2f, _length), Thickness);
        _zone.Position = new Vector2(_length / 2f, 0f);
        QueueRedraw();
        if (back > BackTime)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    public override void _Draw()
    {
        var size = Art.GetSize();
        float scale = (Thickness + 2f) / size.Y;
        float tip = Mathf.Min(TipPixels * scale, _length);
        float half = (Thickness + 2f) / 2f;
        DrawTextureRectRegion(Art, new Rect2(0f, -half, _length - tip, half * 2f), new Rect2(size.X * 0.2f, 0f, size.X * 0.4f, size.Y));
        DrawTextureRectRegion(Art, new Rect2(_length - tip, -half, tip, half * 2f), new Rect2(size.X - TipPixels, 0f, TipPixels, size.Y));
    }
}
