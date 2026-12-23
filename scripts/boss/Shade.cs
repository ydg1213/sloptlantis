using Godot;

namespace Fisola;

/// <summary>
/// 바닥에 길게 드리운 그림자. 발밑의 짙은 타원과, 주인(Caster)의 자세를 그대로 따라 하는 검은 모습으로 이루어진다.
/// 눈보라보다 앞에 그려져 흐려지지 않는다. 노드 위치가 바닥이다.
/// </summary>
public partial class Shade : Node2D
{
    /// <summary>그림자를 드리우는 그림.</summary>
    public AnimatedSprite2D Caster { get; set; }
    [Export] public Vector2 Size = new(92f, 13f);
    [Export] public Color Color = new(0.07f, 0.02f, 0.2f, 0.92f);
    [Export] public Color RimColor = new(0.62f, 0.2f, 0.95f, 0.9f);
    /// <summary>바닥에 누운 모습의 길이 비율.</summary>
    [Export] public float Length = 0.62f;

    private readonly Sprite2D _figure = new() { Centered = false };
    private float _grown;
    private float _time;

    public override void _Ready()
    {
        ZAsRelative = false;
        ZIndex = 6;
        _figure.Modulate = new Color(Color, 0.8f);
        _figure.Material = Silhouette();
        AddChild(_figure);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        _grown = Mathf.MoveToward(_grown, 1f, (float)delta * 4f);
        CastFigure();
        QueueRedraw();
    }

    public override void _Draw()
    {
        float pulse = 1f + 0.06f * Mathf.Sin(_time * 7f);
        Oval(Size * pulse + new Vector2(6f, 4f), RimColor);
        Oval(Size * pulse, Color);
    }

    private void Oval(Vector2 size, Color color)
    {
        for (float y = 0f; y < size.Y; y += 1f)
        {
            float edge = (y + 0.5f - size.Y / 2f) / (size.Y / 2f);
            float half = Mathf.Round(size.X / 2f * _grown * Mathf.Sqrt(Mathf.Max(0f, 1f - edge * edge)));
            DrawRect(new Rect2(-half, Mathf.Round(y - size.Y * 0.28f), half * 2f, 1f), color);
        }
    }

    /// <summary>지금 자세를 위아래로 뒤집어 바닥 쪽으로 눕힌다.</summary>
    private void CastFigure()
    {
        if (Caster?.SpriteFrames == null)
            return;
        var texture = Caster.SpriteFrames.GetFrameTexture(Caster.Animation, Caster.Frame);
        if (texture == null)
            return;
        var size = texture.GetSize();
        // 그림의 왼쪽 위 모서리를 바닥에서 잰 자리.
        var corner = Caster.Position + (Caster.Offset - (Caster.Centered ? size / 2f : Vector2.Zero)) * Caster.Scale - Position;
        float length = Length * _grown;
        _figure.Texture = texture;
        _figure.TextureFilter = Caster.TextureFilter;
        _figure.FlipH = Caster.FlipH;
        _figure.Scale = new Vector2(Caster.Scale.X, -Caster.Scale.Y * length);
        _figure.Position = new Vector2(corner.X, -corner.Y * length);
    }

    /// <summary>그림의 모양만 남기고 한 가지 색으로 채운다. 색은 Modulate가 정한다.</summary>
    private static ShaderMaterial Silhouette() => new()
    {
        Shader = new Shader { Code = "shader_type canvas_item; varying vec4 tint; void vertex() { tint = COLOR; } void fragment() { COLOR = vec4(tint.rgb, tint.a * step(0.5, texture(TEXTURE, UV).a)); }" },
    };
}
