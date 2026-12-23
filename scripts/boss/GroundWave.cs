using Godot;

namespace Fisola;

/// <summary>바닥을 따라 달리는 물결. 뛰어넘어야 한다. 노드 위치가 바닥이고, 정해진 거리를 가면 사라진다.</summary>
public partial class GroundWave : Node2D, IResettable
{
    public float Speed { get; set; } = 180f;
    public float Range { get; set; } = 300f;
    public Vector2 Size { get; set; } = new(20f, 18f);
    public int Damage { get; set; } = 1;
    public Color Color { get; set; } = new(0.45f, 0.8f, 1f);
    /// <summary>오른쪽으로 달리는 그림. 비워 두면 물마루를 직접 그린다.</summary>
    public SpriteFrames Art { get; set; }
    public StringName ArtAnimation { get; set; } = "wave";

    private float _travelled;

    public override void _Ready()
    {
        ZIndex = 4;
        AddToGroup(Groups.Resettable);
        AddChild(new StrikeZone { Size = Size, Damage = Damage, Live = true, Position = new Vector2(0f, -Size.Y / 2f) });
        if (Art == null)
            return;
        var sprite = GlitchPaint.Play(this, Art, ArtAnimation);
        sprite.FlipH = Speed < 0f;
        // 그림의 맨 아랫줄이 바닥에 살짝 묻히게 놓는다.
        sprite.Position = new Vector2(0f, 2f - Art.GetFrameTexture(ArtAnimation, 0).GetHeight() / 2f);
    }

    public override void _PhysicsProcess(double delta)
    {
        Position += new Vector2(Speed * (float)delta, 0f);
        _travelled += Mathf.Abs(Speed) * (float)delta;
        Modulate = new Color(1f, 1f, 1f, Mathf.Clamp((Range - _travelled) / 40f, 0f, 1f));
        if (_travelled >= Range)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    public override void _Draw()
    {
        if (Art != null)
            return;
        float way = Mathf.Sign(Speed);
        // 앞으로 말린 물마루를 2픽셀 기둥으로 그린다.
        for (float x = -Size.X / 2f; x < Size.X / 2f; x += 2f)
        {
            float t = (x * way + Size.X / 2f) / Size.X;
            float height = Mathf.Round(Size.Y * Mathf.Sin(Mathf.Pow(t, 0.7f) * Mathf.Pi) / 2f + 1f) * 2f;
            DrawRect(new Rect2(x, -height - 2f, 2f, height + 2f), Color.Darkened(0.7f));
            DrawRect(new Rect2(x, -height, 2f, height), t > 0.55f ? Color : Color.Darkened(0.3f));
            DrawRect(new Rect2(x, -height, 2f, 2f), Colors.White);
        }
    }
}
