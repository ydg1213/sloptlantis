using Godot;

namespace Fisola;

/// <summary>포물선으로 떨어지는 불똥. 바닥에 닿으면 불티가 튄다.</summary>
public partial class Ember : EnemyShot
{
    private float _time;

    public Ember()
    {
        Radius = 6f;
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var back = -Velocity.Normalized();
        for (int i = 5; i >= 1; i--)
        {
            var at = (back * i * 5f + back.Orthogonal() * Mathf.Sin(_time * 30f + i) * 1.5f).Round();
            float size = 9f - i * 1.4f;
            DrawRect(new Rect2(at - Vector2.One * size / 2f, Vector2.One * size), new Color(Color.Lerp(new Color(0.8f, 0.15f, 0.1f), i / 5f), 0.9f - i * 0.12f));
        }
        base._Draw();
    }

    protected override void Shatter(bool solid) =>
        Splash.Burst(GetParent<Node2D>(), Vector2.Up, 10, 90f, Color, 0f, 240f, 70f, GlobalPosition);
}
