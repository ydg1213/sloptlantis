using Godot;

namespace Fisola;

/// <summary>
/// 바위로 막힌 숨은 통로. 에코 소나가 닿으면 투명해지며 지나갈 수 있게 된다. 노드 위치가 왼쪽 위 모서리다.
/// 그 뒤로는 계속 열려 있고, 이어하기를 해도 열려 있다.
/// </summary>
[Tool]
public partial class HiddenPassage : StaticBody2D, IEchoRevealable
{
    private Vector2 _size = new(64f, 64f);
    private CollisionShape2D _shapeNode;

    [Export]
    public Vector2 Size
    {
        get => _size;
        set
        {
            _size = value;
            RectCollision.Resize(_shapeNode, value);
            QueueRedraw();
        }
    }

    [Export] public Texture2D Texture;
    /// <summary>텍스처에서 이어 그릴 부분(픽셀)과 그 부분의 월드 크기.</summary>
    [Export] public Rect2 TextureRegion = new(0f, 1280f, 512f, 256f);
    [Export] public Vector2 TileSize = new(128f, 64f);
    [Export] public float RevealedAlpha = 0.18f;

    public bool IsRevealed { get; private set; }
    public Rect2 EchoBounds => new(GlobalPosition, _size);

    public override void _Ready()
    {
        _shapeNode = RectCollision.Attach(this, _size);
        if (Engine.IsEditorHint())
            return;
        AddToGroup(Groups.EchoRevealable);
        if (GameSession.HasFlag(GameSession.FlagFor(this)))
            Reveal();
    }

    public void Reveal()
    {
        if (IsRevealed)
            return;
        IsRevealed = true;
        GameSession.Raise(GameSession.FlagFor(this));
        _shapeNode.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
        CreateTween().TweenProperty(this, "modulate:a", RevealedAlpha, 0.6f);
    }

    public override void _Draw()
    {
        var area = new Rect2(Vector2.Zero, _size);
        if (Texture == null)
        {
            DrawRect(area, new Color(0.35f, 0.33f, 0.7f));
            return;
        }

        var ratio = TextureRegion.Size / TileSize;
        for (float y = 0f; y < _size.Y; y += TileSize.Y)
        {
            for (float x = 0f; x < _size.X; x += TileSize.X)
            {
                var part = new Rect2(x, y, TileSize).Intersection(area);
                DrawTextureRectRegion(Texture, part, new Rect2(TextureRegion.Position, part.Size * ratio));
            }
        }
        // 가까이서 보면 눈치챌 수 있는 옅은 금.
        DrawPolyline(new[]
        {
            new Vector2(_size.X * 0.5f, 0f), new Vector2(_size.X * 0.4f, _size.Y * 0.3f),
            new Vector2(_size.X * 0.6f, _size.Y * 0.6f), new Vector2(_size.X * 0.45f, _size.Y),
        }, new Color(0.08f, 0.1f, 0.35f, 0.7f), 1.5f);
    }
}
