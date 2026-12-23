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
        float fade = live ? Mathf.Clamp(1f - (_time - Delay - LiveTime) / 0.25f, 0f, 1f) : 1f;
        if (!live)
        {
            float grown = _time / Delay;
            DrawRect(new Rect2(-Size.X / 2f, -Size.Y, Size.X, Size.Y), new Color(1f, 0.45f, 0.4f, 0.05f + 0.13f * grown));
            DrawRect(new Rect2(-Size.X / 2f, -3f, Size.X, 3f), new Color(1f, 0.4f, 0.4f, 0.85f));
        }
        else
            DrawRect(new Rect2(-Size.X / 2f + 3f, -Size.Y, Size.X - 6f, Size.Y), new Color(1f, 0.72f, 0.55f, 0.4f * fade));
        int count = live ? 46 : 9;
        for (int i = 0; i < count; i++)
        {
            // 거품마다 정해진 자리와 빠르기로 오른다.
            float seed = Mathf.PosMod(i * 0.6180339f, 1f);
            float up = Mathf.PosMod(seed * 7.3f + _time * (live ? 2.6f : 0.7f) * (0.7f + seed * 0.6f), 1f);
            float x = (Mathf.PosMod(i * 0.7548f, 1f) - 0.5f) * (Size.X - 6f) + Mathf.Sin(_time * 9f + i) * 2f;
            float r = (live ? 2.5f : 1.5f) + seed * (live ? 4f : 1.5f);
            var at = new Vector2(x, -up * Size.Y).Round();
            DrawCircle(at, r, new Color(1f, 0.9f, 0.8f, (live ? 0.55f : 0.4f) * fade));
            DrawArc(at, r, 0f, Mathf.Tau, 10, new Color(1f, 1f, 1f, 0.9f * fade), 1f);
        }
    }
}
