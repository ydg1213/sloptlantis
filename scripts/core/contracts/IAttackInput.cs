using Godot;

namespace Fisola;

/// <summary>공격 컴포넌트가 읽는 입력.</summary>
public interface IAttackInput
{
    bool AttackPressed { get; }
    bool AttackHeld { get; }

    /// <summary>origin에서 겨누는 곳까지의 거리와 방향(월드 좌표).</summary>
    Vector2 AimFrom(Vector2 origin);
}
