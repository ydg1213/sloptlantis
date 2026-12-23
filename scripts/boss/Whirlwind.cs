using Godot;

namespace Fisola;

/// <summary>눈가루가 도는 낮은 회오리. 노드 위치가 바닥이고, 정해진 거리를 가면 흩어진다.</summary>
public partial class Whirlwind : Node2D, IResettable
{
    public float Speed { get; set; } = 150f;
    public Vector2 Size { get; set; } = new(26f, 34f);
    public float Range { get; set; } = 420f;
    public int Damage { get; set; } = 1;

    private StrikeZone _zone;
    private float _travelled;

    public override void _Ready()
    {
        ZIndex = 4;
        AddToGroup(Groups.Resettable);
        _zone = new StrikeZone { Size = Size - new Vector2(8f, 4f), Damage = Damage, Live = true, Position = new Vector2(0f, -Size.Y / 2f) };
        AddChild(_zone);
        var sprite = EffectArt.Play(this, "whirl");
        sprite.Scale = new Vector2((Size.X + 8f) / 74f, (Size.Y + 6f) / 92f);
        sprite.FlipH = Speed < 0f;
        EffectArt.Stand(sprite);
    }

    public override void _PhysicsProcess(double delta)
    {
        Position += new Vector2(Speed * (float)delta, 0f);
        _travelled += Mathf.Abs(Speed) * (float)delta;
        float left = Mathf.Clamp((Range - _travelled) / 50f, 0f, 1f);
        Modulate = new Color(1f, 1f, 1f, left);
        _zone.Live = left > 0.5f;
        if (left <= 0f)
            QueueFree();
    }

    public void ResetState() => QueueFree();
}
