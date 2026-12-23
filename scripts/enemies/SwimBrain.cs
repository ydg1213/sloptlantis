using Godot;

namespace Fisola;

/// <summary>
/// 좌우로 오가며 위아래로 흔들린다. ChaseRadius가 0보다 크면 가까이 온 플레이어를 쫓아가고,
/// 집에서 너무 멀어지면 돌아온다. FlyMovement와 함께 쓰면 하늘을 나는 적도 된다.
/// </summary>
public partial class SwimBrain : EnemyBrain
{
    [Export] public float Range = 70f;
    [Export] public float WaveHeight = 10f;
    [Export] public float WaveSpeed = 2f;
    [Export] public float ChaseRadius;
    [Export] public float MaxChaseDistance = 160f;
    /// <summary>물 밖에 있는 플레이어는 쫓지 않는다.</summary>
    [Export] public bool OnlyInWater = true;

    private float _side = 1f;
    private float _time;
    private bool _returning;

    public override void Restart()
    {
        base.Restart();
        _returning = false;
    }

    protected override void Think(CharacterBody2D body, float delta)
    {
        _time += delta;
        var fromHome = body.GlobalPosition - Home;
        if (fromHome.Length() > MaxChaseDistance)
            _returning = true;
        else if (fromHome.Length() < 16f)
            _returning = false;

        if (!_returning && EnemySight.Find(body, ChaseRadius, OnlyInWater) is { } target)
        {
            Direction = (target - body.GlobalPosition).Normalized();
            return;
        }

        if (_returning)
        {
            Direction = -fromHome.Normalized();
            return;
        }

        bool pastEnd = Mathf.Abs(fromHome.X) > Range && Mathf.Sign(fromHome.X) == Mathf.Sign(_side);
        bool wall = body.IsOnWall() && body.GetWallNormal().X * _side < 0f;
        if (pastEnd || wall)
            _side = -_side;
        float targetY = Mathf.Sin(_time * WaveSpeed) * WaveHeight;
        Direction = new Vector2(_side * 0.6f, Mathf.Clamp((targetY - fromHome.Y) / 12f, -0.6f, 0.6f));
    }
}
