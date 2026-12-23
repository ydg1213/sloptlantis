using Godot;

namespace Fisola;

/// <summary>공기 방울을 꼬리처럼 끌고 가는 쇠 포탄.</summary>
public partial class Cannonball : EnemyShot
{
    private float _time;

    public Cannonball()
    {
        Radius = 6f;
        Color = new Color(0.3f, 0.28f, 0.36f);
        LifeTime = 6f;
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
        for (int i = 1; i <= 4; i++)
        {
            float sway = Mathf.Sin(_time * 14f + i * 2f) * 2.5f;
            DrawArc(back * (7f + i * 6f) + back.Orthogonal() * sway, 3.4f - i * 0.6f, 0f, Mathf.Tau, 8, new Color(0.85f, 0.97f, 1f, 0.75f - i * 0.12f), 1f);
        }
        base._Draw();
    }
}
