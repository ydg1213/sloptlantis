using Godot;

namespace Fisola;

/// <summary>
/// 독이나 폭발처럼 직접 때리지 않은 피해를 받는 대상. 보스는 이것을 맞은 것으로 치지 않으므로, 받아치기나 분신 찾기에 끼어들지 않는다.
/// </summary>
public interface IAfflictable
{
    bool Afflict(int amount, Vector2 sourcePosition);
    /// <summary>더 싸울 수 없게 쓰러졌는지.</summary>
    bool IsDefeated { get; }
}
