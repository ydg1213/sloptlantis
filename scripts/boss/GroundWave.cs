using Godot;

namespace Fisola;

/// <summary>바닥을 따라 달리는 물결. 뛰어넘어야 한다. 노드 위치가 바닥이고, 정해진 거리를 가면 사라진다.</summary>
public partial class GroundWave : Node2D, IResettable
{
    public float Speed { get; set; } = 180f;
    public float Range { get; set; } = 300f;
    public Vector2 Size { get; set; } = new(20f, 18f);
    public int Damage { get; set; } = 1;
    /// <summary>물결의 재질(wave_water, wave_soul, wave_fire, wave_dust). Art를 주면 쓰지 않는다.</summary>
    public StringName Theme { get; set; } = "wave_water";
    /// <summary>오른쪽으로 달리는 그림. 비워 두면 Theme의 그림을 쓴다.</summary>
    public SpriteFrames Art { get; set; }
    public StringName ArtAnimation { get; set; } = "wave";

    private float _travelled;

    public override void _Ready()
    {
        ZIndex = 4;
        AddToGroup(Groups.Resettable);
        AddChild(new StrikeZone { Size = Size, Damage = Damage, Live = true, Position = new Vector2(0f, -Size.Y / 2f) });
        if (Art == null)
        {
            EffectArt.Stand(EffectArt.Play(this, Theme)).FlipH = Speed < 0f;
            return;
        }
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
}
