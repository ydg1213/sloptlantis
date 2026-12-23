using Godot;

namespace Fisola;

/// <summary>땅 위를 좌우로 오간다. 벽이나 낭떠러지, 정해진 범위의 끝에서 돌아선다.</summary>
public partial class WalkPatrolBrain : EnemyBrain
{
    [Export] public float Range = 80f;
    /// <summary>발밑이 비었는지 확인할 앞쪽 거리와 깊이.</summary>
    [Export] public Vector2 LedgeProbe = new(12f, 20f);

    protected float Side { get; set; } = 1f;

    protected override void Think(CharacterBody2D body, float delta) => Patrol(body);

    protected void Patrol(CharacterBody2D body)
    {
        if (body.IsOnFloor())
        {
            float offset = body.GlobalPosition.X - Home.X;
            bool pastEnd = Mathf.Abs(offset) > Range && Mathf.Sign(offset) == Mathf.Sign(Side);
            if (pastEnd || IsBlocked(body, Side))
                Side = -Side;
        }
        Direction = new Vector2(Side, 0f);
    }

    /// <summary>그쪽으로 더 갈 수 없는지(벽 또는 낭떠러지).</summary>
    protected bool IsBlocked(CharacterBody2D body, float side)
    {
        if (body.IsOnWall() && body.GetWallNormal().X * side < 0f)
            return true;
        var from = body.GlobalPosition + new Vector2(LedgeProbe.X * side, 0f);
        var query = PhysicsRayQueryParameters2D.Create(from, from + new Vector2(0f, LedgeProbe.Y), PhysicsLayers.World);
        return body.GetWorld2D().DirectSpaceState.IntersectRay(query).Count == 0;
    }
}
