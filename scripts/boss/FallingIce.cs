using System;
using Godot;

namespace Fisola;

/// <summary>천장에서 떨다가 떨어지는 고드름. 노드 위치가 고드름의 위쪽 끝이다.</summary>
public partial class FallingIce : Node2D, IResettable
{
    public Texture2D Art { get; set; }
    public float ArtScale { get; set; } = 0.4f;
    public float Delay { get; set; } = 0.6f;
    public float Gravity { get; set; } = 620f;
    public float Floor { get; set; }
    public int Damage { get; set; } = 1;
    /// <summary>떨어지기 시작할 때 부른다.</summary>
    public Action Fell { get; set; }

    private StrikeZone _zone;
    private Vector2 _size;
    private float _time;
    private float _speed;

    public override void _Ready()
    {
        ZIndex = 4;
        AddToGroup(Groups.Resettable);
        _size = Art.GetSize() * ArtScale;
        _zone = new StrikeZone { Size = new Vector2(_size.X * 0.55f, _size.Y * 0.8f), Damage = Damage, Position = new Vector2(0f, _size.Y / 2f) };
        AddChild(_zone);
    }

    public override void _PhysicsProcess(double delta)
    {
        float before = _time;
        _time += (float)delta;
        QueueRedraw();
        if (_time < Delay)
            return;
        if (before < Delay)
        {
            Fell?.Invoke();
            _zone.Live = true;
        }
        _speed += Gravity * (float)delta;
        GlobalPosition += new Vector2(0f, _speed * (float)delta);
        if (GlobalPosition.Y + _size.Y < Floor)
            return;
        Splash.Burst(GetParent<Node2D>(), Vector2.Up, 14, 130f, new Color(0.8f, 0.95f, 1f), 0f, 200f, 80f, new Vector2(GlobalPosition.X, Floor - 4f));
        QueueFree();
    }

    public void ResetState() => QueueFree();

    public override void _Draw()
    {
        bool waiting = _time < Delay;
        float shake = waiting ? Mathf.Round(Mathf.Sin(_time * 70f) * 1.5f) : 0f;
        // 자라나듯 내려온 뒤 떨어진다.
        float grown = waiting ? Mathf.Min(1f, 0.35f + _time / Delay) : 1f;
        DrawTextureRect(Art, new Rect2(-_size.X / 2f + shake, _size.Y * (grown - 1f), _size.X, _size.Y), false);
        if (waiting)
            DrawRect(new Rect2(-1f, _size.Y * grown, 2f, Floor - GlobalPosition.Y - _size.Y * grown), new Color(1f, 0.4f, 0.45f, 0.28f));
    }
}
