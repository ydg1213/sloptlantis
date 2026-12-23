using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>한 점 둘레의 적을 한꺼번에 다치게 하는 도우미. 직접 때린 것으로 치지 않는 피해만 준다.</summary>
public static class Blast
{
    private const int MaxTargets = 24;

    /// <summary>owner와 같은 세계에서 center 둘레의 적을 찾는다.</summary>
    public static IEnumerable<IAfflictable> Around(Node2D owner, Vector2 center, float radius)
    {
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = new CircleShape2D { Radius = radius },
            Transform = new Transform2D(0f, center),
            CollisionMask = PhysicsLayers.Enemy,
            CollideWithAreas = true,
        };
        var seen = new HashSet<ulong>();
        foreach (var hit in owner.GetWorld2D().DirectSpaceState.IntersectShape(query, MaxTargets))
        {
            var node = hit["collider"].AsGodotObject();
            if (node is IAfflictable target && seen.Add(node.GetInstanceId()))
                yield return target;
        }
    }

    public static void Strike(Node2D owner, Vector2 center, float radius, int damage)
    {
        foreach (var target in Around(owner, center, radius))
            target.Afflict(damage, center);
    }
}
