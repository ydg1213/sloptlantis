using Godot;

namespace Fisola;

/// <summary>
/// 가시 같은 지형 피해를 받는 대상. 적은 이 인터페이스를 구현하지 않으므로 가시에 맞지 않는다.
/// </summary>
public interface IHazardTarget : IDamageable
{
    /// <summary>몸 충돌 범위(전역 좌표).</summary>
    Rect2 Bounds { get; }
}
