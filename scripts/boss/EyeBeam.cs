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

    /// <summary>광선 그림의 이름(beam, jet). 모으는 빛, 터지는 빛, 바닥에 닿는 빛은 이름 뒤에 _charge, _flash, _floor가 붙는다.</summary>
    public string Theme { get; set; } = "beam";

    /// <summary>겨눔이 굳는 순간과 쏘는 순간 부른다.</summary>
    public Action Locked { get; set; }
    public Action Fired { get; set; }

    private const float Length = 640f;
    private const float FadeTime = 0.12f;
    /// <summary>광선 그림에서 몸통이 차지하는 두께(게임의 칸).</summary>
    private const float ArtThickness = 14f;

    private AnimatedSprite2D _glow;
    private AnimatedSprite2D _impact;
    private StrikeZone _zone;
    private float _time;

    public override void _Ready()
    {
        ZIndex = 5;
        AddToGroup(Groups.Resettable);
        _zone = new StrikeZone { Size = new Vector2(Length, Thickness), Damage = Damage, Position = new Vector2(Length / 2f, 0f) };
        AddChild(_zone);
        _glow = EffectArt.Play(this, Theme + "_charge");
    }

    public override void _PhysicsProcess(double delta)
    {
        float before = _time;
        _time += (float)delta;
        if (before < AimTime && _time >= AimTime)
            Locked?.Invoke();
        if (before < AimTime + LockTime && _time >= AimTime + LockTime)
            Open();
        GlobalPosition = Eye.GlobalPosition;
        if (_time < AimTime)
            Rotation = (Stage.PlayerPosition - GlobalPosition).Angle();
        _zone.Live = _time > AimTime + LockTime && _time < AimTime + LockTime + FireTime;
        if (_impact != null)
            Settle();
        QueueRedraw();
        if (_time > AimTime + LockTime + FireTime + FadeTime)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    private float Shot => _time - AimTime - LockTime;

    /// <summary>쏘는 순간의 빛과, 바닥에서 끓어오르는 빛을 붙인다.</summary>
    private void Open()
    {
        Fired?.Invoke();
        _glow.QueueFree();
        _glow = EffectArt.Play(this, Theme + "_flash");
        _glow.ZIndex = 1;
        _impact = EffectArt.Play(this, Theme + "_floor");
        _impact.ZIndex = 1;
        Settle();
    }

    /// <summary>끝나 갈수록 가늘어진다. 바닥의 빛은 광선이 기울어도 똑바로 선다.</summary>
    private void Settle()
    {
        float left = Mathf.Clamp(1f - (Shot - FireTime) / FadeTime, 0f, 1f);
        _glow.Scale = Vector2.One * EffectArt.Scale * left * Thickness / ArtThickness;
        float reach = FloorDistance();
        _impact.Visible = reach < Length;
        _impact.Rotation = -Rotation;
        _impact.Scale = Vector2.One * EffectArt.Scale * left;
        _impact.Position = new Vector2(reach, 0f) + (new Vector2(0f, 1f - EffectArt.FrameSize(_impact.Animation).Y * _impact.Scale.Y / 2f)).Rotated(-Rotation);
    }

    public override void _Draw()
    {
        if (Shot < 0f)
        {
            bool locked = _time >= AimTime;
            DrawLine(Vector2.Zero, new Vector2(FloorDistance(), 0f), locked ? new Color(1f, 0.35f, 0.4f, 0.85f) : new Color(0.4f, 0.95f, 1f, 0.45f), locked ? 2f : 1f);
            return;
        }
        // 이어지는 그림을 바닥에 닿을 때까지 늘어놓는다.
        float width = Mathf.Clamp(1f - (Shot - FireTime) / FadeTime, 0f, 1f) * Thickness / ArtThickness * EffectArt.Scale;
        var piece = EffectArt.FrameAt(Theme, Shot);
        var size = piece.GetSize();
        float reach = FloorDistance();
        for (float x = 0f; x < reach; x += size.X * EffectArt.Scale)
        {
            float shown = Mathf.Min(1f, (reach - x) / (size.X * EffectArt.Scale));
            DrawTextureRectRegion(piece, new Rect2(x, -size.Y * width / 2f, size.X * EffectArt.Scale * shown, size.Y * width), new Rect2(Vector2.Zero, new Vector2(size.X * shown, size.Y)));
        }
    }

    /// <summary>광선이 바닥에 닿는 거리. 그 아래로는 그리지 않는다.</summary>
    private float FloorDistance()
    {
        float down = Mathf.Sin(Rotation);
        return down > 0.05f ? Mathf.Min(Length, (Stage.Floor - GlobalPosition.Y) / down) : Length;
    }
}
