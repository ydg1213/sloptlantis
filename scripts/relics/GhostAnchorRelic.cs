using Godot;

namespace Fisola;

/// <summary>공격을 몇 번 맞힐 때마다 유령 닻이 떨어져 그 적과 둘레를 내려친다.</summary>
public partial class GhostAnchorRelic : Charm
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public int HitsPerAnchor = 5;
    [Export] public int Damage = 4;
    [Export] public float Radius = 26f;
    [Export] public float FallHeight = 90f;
    [Export] public float FallTime = 0.22f;
    [Export] public Texture2D Texture { get; set; }
    [Export] public float TextureScale = 0.25f;
    [Export] public Color Color = new(0.6f, 1f, 0.9f, 0.8f);

    private int _hits;

    protected override void OnEquipped() => Attack.Struck += Count;

    protected override void OnUnequipped() => Attack.Struck -= Count;

    public override void _Ready() => Attack.Hit += OnHit;

    private void Count() => _hits++;

    private void OnHit(AttackHit hit)
    {
        if (!Equipped || !hit.Hurt || _hits < HitsPerAnchor - 1)
            return;
        // Struck은 이 신호보다 뒤에 오므로 이번 타격까지 센 셈이 된다.
        _hits = -1;
        Drop(hit.Target);
    }

    private void Drop(Node2D target)
    {
        var body = Attack.Body;
        var anchor = new Sprite2D { Texture = Texture, Scale = Vector2.One * TextureScale, Modulate = Color, ZIndex = 6 };
        body.GetParent().AddChild(anchor);
        var place = target.GlobalPosition;
        anchor.GlobalPosition = place - new Vector2(0f, FallHeight);
        var tween = anchor.CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.TweenProperty(anchor, "global_position", place, FallTime).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() =>
        {
            Blast.Strike(body, place, Radius, Damage);
            EffectArt.Leave(body, "burst_body", place, Color, 1.3f);
        }));
        tween.TweenProperty(anchor, "modulate:a", 0f, 0.3f);
        tween.TweenCallback(Callable.From(anchor.QueueFree));
    }
}
