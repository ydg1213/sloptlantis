using System;
using Godot;

namespace Fisola;

/// <summary>바닥에서 천장까지 오르는 뜨거운 거품 기둥. 오르기 전에 옅은 거품이 자리를 알려 준다. 노드 위치가 바닥이다.</summary>
public partial class BubbleColumn : Node2D, IResettable
{
    public Vector2 Size { get; set; } = new(36f, 192f);
    public float Delay { get; set; } = 0.75f;
    public float LiveTime { get; set; } = 0.5f;
    public int Damage { get; set; } = 1;
    /// <summary>기둥이 오르는 순간 부른다.</summary>
    public Action Rose { get; set; }

    private StrikeZone _zone;
    private float _time;

    public override void _Ready()
    {
        ZIndex = 4;
        AddToGroup(Groups.Resettable);
        _zone = new StrikeZone { Size = Size - new Vector2(8f, 0f), Damage = Damage, Position = new Vector2(0f, -Size.Y / 2f) };
        AddChild(_zone);
    }

    public override void _PhysicsProcess(double delta)
    {
        float before = _time;
        _time += (float)delta;
        if (before < Delay && _time >= Delay)
            Rose?.Invoke();
        _zone.Live = _time >= Delay && _time < Delay + LiveTime;
        QueueRedraw();
        if (_time > Delay + LiveTime + 0.25f)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    public override void _Draw()
    {
        bool live = _time >= Delay;
        if (!live)
        {
            // 옅은 거품이 점점 또렷해지고, 바닥이 끓어오른다.
            float grown = _time / Delay;
            Stack("simmer", 1f, new Color(1f, 1f, 1f, 0.35f + 0.65f * grown));
            Boil(0.35f + 0.4f * grown);
            return;
        }
        float fade = Mathf.Clamp(1f - (_time - Delay - LiveTime) / 0.25f, 0f, 1f);
        Stack("steam", Mathf.Min(1f, 0.5f + (_time - Delay) / 0.1f) * (0.4f + 0.6f * fade), new Color(1f, 1f, 1f, 0.92f * fade));
        Boil(fade);
    }

    /// <summary>위아래로 이어지는 그림을 바닥에서 천장까지 쌓는다.</summary>
    private void Stack(StringName art, float width, Color color)
    {
        var piece = EffectArt.FrameAt(art, _time);
        var size = piece.GetSize();
        float wide = Size.X * width;
        float tall = size.Y * EffectArt.Scale;
        for (float y = 0f; y < Size.Y; y += tall)
        {
            float shown = Mathf.Min(1f, (Size.Y - y) / tall);
            DrawTextureRectRegion(piece, new Rect2(-wide / 2f, -y - tall * shown, wide, tall * shown), new Rect2(0f, size.Y * (1f - shown), size.X, size.Y * shown), color);
        }
    }

    private void Boil(float grown)
    {
        var piece = EffectArt.FrameAt("jet_floor", _time);
        var size = piece.GetSize() * EffectArt.Scale * new Vector2(Size.X / 40f, grown);
        DrawTextureRect(piece, new Rect2(-size.X / 2f, 1f - size.Y, size.X, size.Y), false);
    }
}
