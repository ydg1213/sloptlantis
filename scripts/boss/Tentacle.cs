using System;
using Godot;

namespace Fisola;

/// <summary>
/// 싸움터 가장자리에서 한 번 뻗었다가 들어가는 촉수. 노드 위치가 뿌리이고 아래쪽(+Y)으로 뻗는다.
/// 옆으로 뻗게 하려면 노드를 돌린다. 뻗기 전에는 닿을 자리를 촉수의 붉은 그림자로 보여 준다.
/// </summary>
public partial class Tentacle : Node2D, IResettable
{
    private const int Frames = 4;

    public Texture2D Texture { get; set; }
    public float Reach { get; set; } = 200f;
    /// <summary>맞는 범위의 두께.</summary>
    public float Thickness { get; set; } = 26f;
    /// <summary>그림의 두께 배율. 길이는 Reach에 맞춘다.</summary>
    public float Width { get; set; } = 0.55f;
    public float WarnTime { get; set; } = 0.75f;
    public float ExtendTime { get; set; } = 0.13f;
    public float HoldTime { get; set; } = 0.4f;
    public float RetractTime { get; set; } = 0.35f;
    public int Damage { get; set; } = 1;

    /// <summary>뻗는 순간 부른다.</summary>
    public Action Stretched { get; set; }

    private Sprite2D _ghost;
    private Sprite2D _sprite;
    private StrikeZone _zone;
    private float _time;

    public override void _Ready()
    {
        ZIndex = 3;
        AddToGroup(Groups.Resettable);
        // 싸움터 밖으로 물러난 부분은 보이지 않게 자른다.
        var window = new Control
        {
            ClipContents = true,
            Position = new Vector2(-60f, 0f),
            Size = new Vector2(120f, Reach + 8f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        AddChild(window);
        _sprite = new Sprite2D
        {
            Texture = Texture,
            Hframes = Frames,
            Centered = false,
            Offset = new Vector2(-Texture.GetWidth() / Frames / 2f, -Texture.GetHeight()),
            Scale = new Vector2(Width, Reach / Texture.GetHeight()),
            Position = new Vector2(60f, 0f),
        };
        window.AddChild(_sprite);
        _ghost = (Sprite2D)_sprite.Duplicate();
        _ghost.Position = new Vector2(60f, Reach);
        window.AddChild(_ghost);
        _zone = new StrikeZone { Size = new Vector2(Thickness, Reach), Damage = Damage, Position = new Vector2(0f, Reach / 2f) };
        AddChild(_zone);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        float t = _time - WarnTime;
        if (t >= 0f && t < (float)delta)
            Stretched?.Invoke();
        float out01 = t < ExtendTime ? Mathf.Clamp(t / ExtendTime, 0f, 1f)
            : 1f - Mathf.Clamp((t - ExtendTime - HoldTime) / RetractTime, 0f, 1f);
        // 뻗을 때는 끝에서 살짝 되튀고, 들어갈 때는 서서히 빨라진다.
        float shown = t < ExtendTime ? 1f - Mathf.Pow(1f - out01, 3f) : out01 < 1f ? 1f - Mathf.Pow(1f - out01, 2f) : 1f - 0.05f * Mathf.Sin(Mathf.Min((t - ExtendTime) / 0.18f, 1f) * Mathf.Pi);
        _sprite.Position = new Vector2(60f, Reach * shown);
        _sprite.Rotation = 0.03f * Mathf.Sin(_time * 11f) * out01;
        _sprite.Frame = (int)(_time * 9f) % Frames;
        _zone.Live = t > ExtendTime * 0.5f && t < ExtendTime + HoldTime;
        Foretell();
        if (t > ExtendTime + HoldTime + RetractTime)
            QueueFree();
    }

    /// <summary>뻗기 전에 닿을 자리에서 붉은 그림자가 꿈틀거리며 짙어진다.</summary>
    private void Foretell()
    {
        _ghost.Visible = _time < WarnTime;
        _ghost.Frame = _sprite.Frame;
        _ghost.Rotation = 0.02f * Mathf.Sin(_time * 9f);
        _ghost.Modulate = new Color(3f, 0.45f, 0.6f, 0.22f + 0.28f * _time / WarnTime + 0.12f * Mathf.Sin(_time * 22f));
    }

    public void ResetState() => QueueFree();
}
