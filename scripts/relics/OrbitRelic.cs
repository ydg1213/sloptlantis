using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>작은 것들이 둘레를 돌며 닿는 적을 문다.</summary>
public partial class OrbitRelic : Charm
{
    [Export] public Node2D Body { get; set; }
    [Export] public Texture2D Texture { get; set; }
    [Export] public float TextureScale = 0.25f;
    [Export] public int Count = 3;
    [Export] public float Radius = 26f;
    [Export] public float TurnSpeed = 2.6f;
    [Export] public int Damage = 1;
    [Export] public float BiteRadius = 7f;
    /// <summary>같은 적을 다시 물기까지(초).</summary>
    [Export] public float BitePause = 0.8f;

    private readonly List<Sprite2D> _sprites = new();
    private readonly Dictionary<IAfflictable, float> _bitten = new();
    private float _time;

    protected override void OnEquipped()
    {
        for (int i = 0; i < Count; i++)
        {
            var sprite = new Sprite2D { Texture = Texture, Scale = Vector2.One * TextureScale, TextureFilter = CanvasItem.TextureFilterEnum.Nearest, ZIndex = 1 };
            _sprites.Add(sprite);
            Body.CallDeferred(Node.MethodName.AddChild, sprite);
        }
    }

    protected override void OnUnequipped()
    {
        foreach (var sprite in _sprites)
            sprite.QueueFree();
        _sprites.Clear();
        _bitten.Clear();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Equipped || Body is not IMotionStatus status)
            return;
        _time += (float)delta;
        for (int i = 0; i < _sprites.Count; i++)
        {
            float angle = _time * TurnSpeed + Mathf.Tau * i / _sprites.Count;
            var sprite = _sprites[i];
            sprite.Visible = !status.IsDown;
            sprite.Position = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Radius + 3f * Mathf.Sin(_time * 5f + i));
            sprite.Rotation = angle + Mathf.Pi / 2f + 0.25f * Mathf.Sin(_time * 9f + i);
            if (sprite.IsInsideTree() && sprite.Visible)
                Bite(sprite.GlobalPosition);
        }
    }

    private void Bite(Vector2 at)
    {
        foreach (var target in Blast.Around(Body, at, BiteRadius))
        {
            if (_bitten.TryGetValue(target, out float until) && _time < until)
                continue;
            _bitten[target] = _time + BitePause;
            target.Afflict(Damage, at);
        }
    }
}
