using System;
using Godot;

namespace Fisola;

/// <summary>사슬에 매인 닻. 노드 위치가 닻의 아래 끝이다. 박혀 있는 동안에만 때릴 수 있고, 때려도 부서지지는 않는다.</summary>
public partial class ThrownAnchor : StaticBody2D, IDamageable, IResettable
{
    private const float LinkLength = 7f;

    [Signal] public delegate void StruckEventHandler(int amount);

    public Texture2D Art { get; set; }
    public float ArtScale { get; set; } = 1f;
    /// <summary>사슬의 반대쪽 끝(전역 좌표).</summary>
    public Func<Vector2> Hand { get; set; }
    public float Tilt { get; set; }
    /// <summary>사슬이 팽팽한지. 곧 당긴다는 신호다.</summary>
    public bool Taut { get; set; }
    public StrikeZone Blade { get; } = new() { Size = new Vector2(34f, 32f), Position = new Vector2(0f, -17f) };

    private float _time;

    public override void _Ready()
    {
        ZIndex = 3;
        AddToGroup(Groups.Resettable);
        CollisionLayer = 0;
        CollisionMask = 0;
        AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(40f, 54f) }, Position = new Vector2(0f, -27f) });
        AddChild(Blade);
    }

    /// <summary>바닥에 박거나 뽑는다.</summary>
    public void Dig(bool stuck) => SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, stuck ? PhysicsLayers.Enemy : 0u);

    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        EmitSignal(SignalName.Struck, amount);
        return false;
    }

    public void ResetState() => QueueFree();

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = Art.GetSize() * ArtScale;
        var ring = new Vector2(0f, -size.Y + 6f).Rotated(Tilt);
        DrawChain(ring, ToLocal(Hand()));
        DrawSetTransform(Vector2.Zero, Tilt);
        DrawTextureRect(Art, new Rect2(-size.X / 2f, -size.Y + 4f, size.X, size.Y), false);
    }

    private void DrawChain(Vector2 from, Vector2 to)
    {
        float length = from.DistanceTo(to);
        int links = Mathf.Max(1, Mathf.RoundToInt(length / LinkLength));
        float sag = Taut ? 0f : Mathf.Min(26f, length * 0.16f);
        bool flash = Taut && Mathf.PosMod(_time, 0.14f) < 0.07f;
        var light = flash ? new Color(1f, 0.5f, 0.45f) : new Color(0.62f, 0.56f, 0.6f);
        for (int i = 0; i < links; i++)
        {
            float t = (i + 0.5f) / links;
            var at = (from.Lerp(to, t) + new Vector2(0f, sag * Mathf.Sin(t * Mathf.Pi))).Round();
            var half = i % 2 == 0 ? new Vector2(4f, 2.5f) : new Vector2(3f, 1.5f);
            DrawRect(new Rect2(at - half - Vector2.One, half * 2f + Vector2.One * 2f), new Color(0.1f, 0.07f, 0.16f));
            DrawRect(new Rect2(at - half, half * 2f), light);
            if (i % 2 == 0)
                DrawRect(new Rect2(at - new Vector2(2f, 0.5f), new Vector2(4f, 1f)), new Color(0.1f, 0.07f, 0.16f));
        }
    }
}
