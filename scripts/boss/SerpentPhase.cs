using Godot;

namespace Fisola;

/// <summary>
/// 바다뱀. 돌진을 센 공격으로 받아치면 돌진이 깨져 한동안 늘어지고, 그 자리에 한 번 쓸 수 있는 숨구멍이 생긴다.
/// </summary>
public partial class SerpentPhase : BossPhase, IFarewell
{
    [Export] public SwimmerBody Body { get; set; }
    [Export] public Vector2 StartOffset = new(110f, 0f);
    [Export] public float CruiseSpeed = 95f;
    /// <summary>쉬는 동안 플레이어와 두려는 거리.</summary>
    [Export] public float KeepDistance = 150f;

    private Tween _leaving;
    private float _time;

    public override void Appear()
    {
        if (Visible)
            return;
        Visible = true;
        Body.SetPresent(true);
        Body.Confine(Stage.Arena);
        Body.Modulate = Colors.White;
        Body.PlaceAt(Stage.Arena.GetCenter() + StartOffset, Mathf.Pi);
    }

    public override void Restart()
    {
        base.Restart();
        _leaving?.Kill();
        Body.Relax();
        Body.Push(Vector2.Zero);
        Visible = false;
        Body.SetPresent(false);
    }

    /// <summary>천천히 가라앉으며 사라진다.</summary>
    public void Leave()
    {
        if (!Visible)
            return;
        _leaving = CreateTween();
        _leaving.TweenProperty(Body, "modulate:a", 0f, 1.6f);
        _leaving.TweenCallback(Callable.From(() =>
        {
            Visible = false;
            Body.SetPresent(false);
        }));
    }

    /// <summary>플레이어와 거리를 두고 싸움터를 천천히 맴돈다.</summary>
    protected override void Idle(float delta)
    {
        _time += delta;
        var player = Stage.PlayerPosition;
        float side = Body.GlobalPosition.X >= player.X ? 1f : -1f;
        // 벽 쪽에 몰렸으면 반대편으로 돌아 나온다.
        if (Mathf.Abs(Stage.ClampX(player.X + side * KeepDistance, 50f) - player.X) < KeepDistance * 0.6f)
            side = -side;
        var wanted = new Vector2(player.X + side * KeepDistance, Stage.Arena.GetCenter().Y + Mathf.Sin(_time * 1.6f) * 45f);
        Body.Steer(wanted, CruiseSpeed, 2.6f, delta);
    }

    protected override void Fall()
    {
        Body.Relax();
        Body.Pose = "stunned";
        Body.Push(new Vector2(0f, 14f));
        Splash.Burst(this, Vector2.Up, 40, 120f, new Color(0.7f, 0.95f, 1f), 0f, -60f, 180f, Body.GlobalPosition);
    }
}
