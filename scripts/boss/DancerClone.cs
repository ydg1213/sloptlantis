using Godot;

namespace Fisola;

/// <summary>눈으로 빚은 분신. 진짜와 똑같이 움직이지만 그림자가 없고, 한 대만 맞아도 부서진다.</summary>
public partial class DancerClone : StaticBody2D, IDamageable, IResettable
{
    public SpriteFrames Frames { get; set; }
    /// <summary>크기와 자리를 그대로 따라 할 그림.</summary>
    public AnimatedSprite2D Look { get; set; }
    public Vector2 StrikeSize { get; set; } = new(52f, 40f);
    public StringName Pose { get; set; } = "stand";
    public bool Threatening { get; set; }
    public float Facing { get; private set; } = 1f;
    public bool Live { get => _zone.Live; set => _zone.Live = value; }

    private readonly StrikeZone _zone = new();
    private AnimatedSprite2D _sprite;
    private PoseAnimator _animator;
    private float _time;

    public override void _Ready()
    {
        ZIndex = 2;
        AddToGroup(Groups.Resettable);
        CollisionLayer = PhysicsLayers.Enemy;
        CollisionMask = 0;
        AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(24f, 56f) } });
        _zone.Size = StrikeSize;
        AddChild(_zone);
        _sprite = new AnimatedSprite2D { SpriteFrames = Frames, Position = Look.Position, Scale = Look.Scale, Offset = Look.Offset, TextureFilter = Look.TextureFilter };
        AddChild(_sprite);
        _animator = new PoseAnimator(_sprite);
        _sprite.Modulate = Colors.Transparent;
    }

    public void Face(float x) => Facing = x < GlobalPosition.X ? -1f : 1f;

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        _animator.Show(Pose);
        _sprite.FlipH = Facing < 0f;
        bool flash = Threatening && Mathf.PosMod(_time, 0.14f) < 0.07f;
        _sprite.Modulate = new Color(flash ? new Color(2.2f, 0.8f, 0.8f) : Colors.White, Mathf.Min(1f, _time / 0.3f));
    }

    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        Shatter();
        return true;
    }

    /// <summary>눈가루로 흩어진다.</summary>
    public void Shatter()
    {
        if (IsQueuedForDeletion())
            return;
        Splash.Burst(GetParent<Node2D>(), Vector2.Up, 34, 130f, new Color(0.88f, 0.96f, 1f), 0f, 120f, 180f, GlobalPosition);
        QueueFree();
    }

    public void ResetState() => QueueFree();
}
