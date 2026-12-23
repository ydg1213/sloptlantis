using Godot;

namespace Fisola;

/// <summary>어깨로 돌진할 때 몸 앞에서 활처럼 휘어 갈라지는 바람.</summary>
public partial class RamWave : Node2D
{
    [Export] public BossFighter Fighter { get; set; }
    /// <summary>몸 가운데에서 본 바람의 맨 앞. X는 앞쪽이다.</summary>
    [Export] public Vector2 Tip = new(38f, -4f);
    [Export] public float HalfHeight = 26f;
    [Export] public Color Color = new(0.55f, 0.9f, 1f);

    public bool Blowing { get; set; }

    /// <summary>그림 가운데에서 바람의 맨 앞까지, 가운데에서 위아래 끝까지의 거리.</summary>
    private const float ArtFront = 19f;
    private const float ArtHalfHeight = 27f;

    private AnimatedSprite2D _sprite;
    private float _strength;

    public override void _Ready()
    {
        _sprite = EffectArt.Play(this, "ram_body");
        _sprite.Visible = false;
    }

    public override void _PhysicsProcess(double delta)
    {
        _strength = Mathf.MoveToward(_strength, Blowing ? 1f : 0f, (float)delta * 8f);
        _sprite.Visible = _strength > 0f;
        if (!_sprite.Visible)
            return;
        float way = Fighter.Facing > 0f ? 1f : -1f;
        _sprite.FlipH = way < 0f;
        _sprite.Position = new Vector2(way * (Tip.X - ArtFront), Tip.Y);
        _sprite.Scale = new Vector2(EffectArt.Scale, EffectArt.Scale * HalfHeight / ArtHalfHeight * _strength);
        _sprite.Modulate = new Color(Color.Lightened(0.3f), _strength);
    }
}
