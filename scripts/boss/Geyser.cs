using System;
using Godot;

namespace Fisola;

/// <summary>바닥에 표시가 보인 뒤 솟구치는 물기둥. 노드 위치가 바닥이다.</summary>
public partial class Geyser : Node2D, IResettable
{
    public float Delay { get; set; } = 0.6f;
    public float LiveTime { get; set; } = 0.35f;
    public Vector2 Size { get; set; } = new(26f, 84f);
    public int Damage { get; set; } = 1;
    public Color Color { get; set; } = new(0.45f, 0.65f, 1f);

    /// <summary>솟구치는 순간 부른다.</summary>
    public Action Erupted { get; set; }

    private StrikeZone _zone;
    private float _time;

    public override void _Ready()
    {
        ZIndex = 4;
        AddToGroup(Groups.Resettable);
        _zone = new StrikeZone { Size = Size - new Vector2(6f, 6f), Damage = Damage, Position = new Vector2(0f, -Size.Y / 2f) };
        AddChild(_zone);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        bool waiting = _time - (float)delta < Delay;
        if (waiting && _time >= Delay)
            Erupted?.Invoke();
        _zone.Live = _time >= Delay && _time < Delay + LiveTime;
        QueueRedraw();
        if (_time > Delay + LiveTime + 0.2f)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    public override void _Draw()
    {
        if (_time < Delay)
        {
            float grown = _time / Delay;
            float half = Size.X / 2f * grown;
            DrawRect(new Rect2(-Size.X / 2f, -2f, Size.X, 2f), new Color(1f, 0.35f, 0.4f, 0.8f));
            DrawRect(new Rect2(-half, -6f, half * 2f, 4f), new Color(1f, 0.6f, 0.6f, 0.5f));
            return;
        }
        float fade = Mathf.Clamp(1f - (_time - Delay - LiveTime) / 0.2f, 0f, 1f);
        float height = Size.Y * Mathf.Min(1f, (_time - Delay) / 0.07f) * fade;
        for (float x = -Size.X / 2f; x < Size.X / 2f; x += 2f)
        {
            float edge = Mathf.Abs(x + 1f) / (Size.X / 2f);
            float top = Mathf.Round(height * (1f - edge * edge * 0.45f) / 2f + Mathf.Sin(x * 1.3f + _time * 40f) * 2f) * 2f;
            DrawRect(new Rect2(x, -top, 2f, top), new Color(edge > 0.75f ? Color.Darkened(0.55f) : edge > 0.4f ? Color : Color.Lightened(0.55f), 0.9f));
        }
    }
}
