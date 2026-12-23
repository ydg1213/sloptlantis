using Godot;

namespace Fisola;

/// <summary>적이 플레이어를 찾는 방법. 쓰러진 플레이어와 벽 너머의 플레이어는 보지 못한다.</summary>
public static class EnemySight
{
    /// <summary>보이면 플레이어의 위치, 아니면 null. mustSwim이면 물속에 있을 때만 본다.</summary>
    public static Vector2? Find(CharacterBody2D body, float radius, bool mustSwim)
    {
        if (radius <= 0f || body.GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
            return null;
        if (player is IMotionStatus motion && (motion.IsDown || (mustSwim && !motion.IsSwimming)))
            return null;
        if (player.GlobalPosition.DistanceTo(body.GlobalPosition) > radius)
            return null;
        var ray = PhysicsRayQueryParameters2D.Create(body.GlobalPosition, player.GlobalPosition, PhysicsLayers.World);
        return body.GetWorld2D().DirectSpaceState.IntersectRay(ray).Count == 0 ? player.GlobalPosition : null;
    }
}
