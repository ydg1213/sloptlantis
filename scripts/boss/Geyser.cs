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

    /// <summary>솟구치는 순간 부른다.</summary>
    public Action Erupted { get; set; }

    /// <summary>솟은 뒤 스러지는 시간.</summary>
    private const float FallTime = 0.2f;

    private AnimatedSprite2D _sprite;
    private StrikeZone _zone;
    private float _time;

    public override void _Ready()
    {
        ZIndex = 4;
        AddToGroup(Groups.Resettable);
        _zone = new StrikeZone { Size = Size - new Vector2(6f, 6f), Damage = Damage, Position = new Vector2(0f, -Size.Y / 2f) };
        AddChild(_zone);
        _sprite = EffectArt.Stand(EffectArt.Play(this, "boil", Delay));
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        bool waiting = _time - (float)delta < Delay;
        if (waiting && _time >= Delay)
        {
            Erupted?.Invoke();
            _sprite.QueueFree();
            _sprite = EffectArt.Stand(EffectArt.Play(this, "geyser", LiveTime + FallTime));
        }
        _zone.Live = _time >= Delay && _time < Delay + LiveTime;
        if (_time > Delay + LiveTime + FallTime)
            QueueFree();
    }

    public void ResetState() => QueueFree();
}
