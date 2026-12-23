using System;
using Godot;

namespace Fisola;

/// <summary>말하는 동안 플레이어를 그 자리에 세워 두는 도우미. 붙잡힌 동안에는 다치지 않고 숨도 줄지 않는다.</summary>
public static class PlayerHold
{
    /// <summary>대사를 넘긴 그 입력으로 뛰거나 공격하지 않도록 조금 뒤에 풀어 준다(초).</summary>
    private const double ReleaseDelay = 0.12;

    public static void Begin(Node2D player, ICrosser crosser, bool onFoot)
    {
        crosser.BeginCrossing();
        crosser.CarryTo(player.GlobalPosition, Vector2.Zero, onFoot);
    }

    /// <summary>풀어 준 뒤 then을 부른다.</summary>
    public static void End(Node owner, ICrosser crosser, Action then = null)
    {
        owner.GetTree().CreateTimer(ReleaseDelay, false, true).Timeout += () =>
        {
            crosser.EndCrossing(Vector2.Zero);
            then?.Invoke();
        };
    }
}
