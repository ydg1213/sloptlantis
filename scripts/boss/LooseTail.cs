using Godot;

namespace Fisola;

/// <summary>잘려 나와 혼자 펄떡이는 꼬리. 플레이어 쪽으로 뛰며, 때리면 한동안 늘어져 가만히 있다.</summary>
public partial class LooseTail : StaticBody2D, IDamageable, IResettable
{
    public Texture2D Art { get; set; }
    public float ArtScale { get; set; } = 0.5f;
    public BossStage Stage { get; set; }
    /// <summary>뛰기 전에 몸을 말고 있는 시간. 이때 붉게 깜빡인다.</summary>
    public float CoilTime { get; set; } = 0.65f;
    public float RestTime { get; set; } = 1.1f;
    public float AirTime { get; set; } = 0.6f;
    public float HopLength { get; set; } = 90f;
    public float HopHeight { get; set; } = 34f;
    public int Toughness { get; set; } = 3;
    public float LimpTime { get; set; } = 6f;

    private enum Part { Rest, Coil, Hop, Limp }

    private Sprite2D _sprite;
    private StrikeZone _zone;
    private Part _part;
    private float _elapsed;
    private float _from;
    private float _to;
    private int _hits;

    public override void _Ready()
    {
        ZIndex = 2;
        AddToGroup(Groups.Resettable);
        CollisionLayer = PhysicsLayers.Enemy;
        CollisionMask = 0;
        AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(40f, 18f) }, Position = new Vector2(0f, -9f) });
        _zone = new StrikeZone { Size = new Vector2(34f, 14f), Position = new Vector2(0f, -9f) };
        AddChild(_zone);
        _sprite = new Sprite2D { Texture = Art, Scale = Vector2.One * ArtScale, Position = new Vector2(0f, -8f), TextureFilter = TextureFilterEnum.Nearest };
        AddChild(_sprite);
    }

    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (_part == Part.Limp)
            return false;
        _hits += amount;
        if (_hits >= Toughness)
            Enter(Part.Limp);
        Splash.Burst(this, Vector2.Up, 8, 80f, new Color(1f, 0.6f, 0.25f), 0f, 220f, 80f);
        return true;
    }

    public void ResetState() => QueueFree();

    public override void _PhysicsProcess(double delta)
    {
        _elapsed += (float)delta;
        float squash = 0f;
        switch (_part)
        {
            case Part.Rest:
                squash = 0.05f * Mathf.Sin(_elapsed * 9f);
                if (_elapsed > RestTime)
                    Enter(Part.Coil);
                break;
            case Part.Coil:
                squash = 0.3f * Mathf.Min(1f, _elapsed / (CoilTime * 0.5f));
                if (_elapsed > CoilTime)
                    Hop();
                break;
            case Part.Hop:
                float t = _elapsed / AirTime;
                squash = -0.15f;
                float high = 4f * HopHeight * t * (1f - t);
                GlobalPosition = new Vector2(Mathf.Lerp(_from, _to, t), Stage.Floor - Mathf.Max(0f, high));
                _sprite.Rotation = (t - 0.5f) * 0.9f * Mathf.Sign(_to - _from);
                if (t >= 1f)
                    Enter(Part.Rest);
                break;
            case Part.Limp:
                squash = 0.12f;
                if (_elapsed > LimpTime)
                    Enter(Part.Rest);
                break;
        }
        _sprite.Scale = new Vector2(ArtScale * (1f - squash), ArtScale * (1f + squash));
        bool flash = _part == Part.Coil && Mathf.PosMod(_elapsed, 0.14f) < 0.07f;
        _sprite.Modulate = _part == Part.Limp ? new Color(0.5f, 0.45f, 0.5f) : flash ? new Color(2.2f, 0.8f, 0.8f) : Colors.White;
    }

    private void Hop()
    {
        _from = GlobalPosition.X;
        float way = Mathf.Clamp(Stage.PlayerPosition.X - _from, -HopLength, HopLength);
        _to = Stage.ClampX(_from + way, 24f);
        _sprite.FlipH = way < 0f;
        Enter(Part.Hop);
    }

    private void Enter(Part part)
    {
        _part = part;
        _elapsed = 0f;
        _zone.Live = part == Part.Hop;
        _sprite.Rotation = 0f;
        if (part == Part.Limp)
            _hits = 0;
        if (part is Part.Limp or Part.Rest)
            GlobalPosition = new Vector2(GlobalPosition.X, Stage.Floor);
    }
}
