using System;
using Godot;

namespace Fisola;

/// <summary>눈에서 나오는 광선 한 번: 따라 겨누기, 멈추기, 발사.</summary>
public partial class EyeBeam : Node2D, IResettable
{
    public BossStage Stage { get; set; }
    public Node2D Eye { get; set; }
    public float AimTime { get; set; } = 0.9f;
    public float LockTime { get; set; } = 0.4f;
    public float FireTime { get; set; } = 0.4f;
    public float Thickness { get; set; } = 14f;
    public int Damage { get; set; } = 2;

    /// <summary>쏠 때 바깥쪽과 안쪽의 색.</summary>
    public Color Glow { get; set; } = new(0.1f, 0.4f, 0.9f, 0.6f);
    public Color Core { get; set; } = new(0.35f, 0.9f, 1f);
    /// <summary>겨눔이 굳는 순간과 쏘는 순간 부른다.</summary>
    public Action Locked { get; set; }
    public Action Fired { get; set; }

    private const float Length = 640f;
    private StrikeZone _zone;
    private float _time;

    public override void _Ready()
    {
        ZIndex = 5;
        AddToGroup(Groups.Resettable);
        _zone = new StrikeZone { Size = new Vector2(Length, Thickness), Damage = Damage, Position = new Vector2(Length / 2f, 0f) };
        AddChild(_zone);
    }

    public override void _PhysicsProcess(double delta)
    {
        float before = _time;
        _time += (float)delta;
        if (before < AimTime && _time >= AimTime)
            Locked?.Invoke();
        if (before < AimTime + LockTime && _time >= AimTime + LockTime)
            Fired?.Invoke();
        GlobalPosition = Eye.GlobalPosition;
        if (_time < AimTime)
            Rotation = (Stage.PlayerPosition - GlobalPosition).Angle();
        _zone.Live = _time > AimTime + LockTime && _time < AimTime + LockTime + FireTime;
        QueueRedraw();
        if (_time > AimTime + LockTime + FireTime + 0.12f)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    public override void _Draw()
    {
        float shot = _time - AimTime - LockTime;
        if (shot < 0f)
        {
            bool locked = _time >= AimTime;
            var color = locked ? new Color(1f, 0.35f, 0.4f, 0.85f) : new Color(0.4f, 0.95f, 1f, 0.45f);
            DrawLine(Vector2.Zero, new Vector2(FloorDistance(), 0f), color, locked ? 2f : 1f);
            DrawCircle(Vector2.Zero, 3f + 6f * Mathf.Min(1f, _time / AimTime), new Color(0.5f, 1f, 1f, 0.7f));
            return;
        }
        float width = Thickness * Mathf.Clamp(1f - (shot - FireTime) / 0.12f, 0f, 1f);
        float reach = FloorDistance();
        DrawRect(new Rect2(0f, -width / 2f - 2f, reach, width + 4f), Glow);
        DrawRect(new Rect2(0f, -width / 2f, reach, width), Core);
        DrawRect(new Rect2(0f, -width / 4f, reach, width / 2f), Colors.White);
        DrawCircle(Vector2.Zero, width * 0.8f, Colors.White);
    }

    /// <summary>광선이 바닥에 닿는 거리. 그 아래로는 그리지 않는다.</summary>
    private float FloorDistance()
    {
        float down = Mathf.Sin(Rotation);
        return down > 0.05f ? Mathf.Min(Length, (Stage.Floor - GlobalPosition.Y) / down) : Length;
    }
}
