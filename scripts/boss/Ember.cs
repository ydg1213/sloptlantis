using Godot;

namespace Fisola;

/// <summary>포물선으로 떨어지는 불똥. 바닥에 닿으면 불티가 튄다.</summary>
public partial class Ember : EnemyShot
{
    public Ember()
    {
        Radius = 6f;
    }

    protected override Node2D Dress()
    {
        var art = new Node2D { Scale = Vector2.One * Radius / 6f };
        EffectArt.Play(art, "ember").Position = new Vector2(-6f, 0f);
        return art;
    }

    protected override void Shatter(bool solid) =>
        Splash.Burst(GetParent<Node2D>(), Vector2.Up, 10, 90f, Color, 0f, 240f, 70f, GlobalPosition);
}
