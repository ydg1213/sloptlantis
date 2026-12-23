using Godot;

namespace Fisola;

/// <summary>
/// 이동 상태가 읽는 입력. 플레이어는 키보드와 패드에서, 적은 AI에서 같은 형태로 넘겨준다.
/// </summary>
public interface IMovementInput
{
    /// <summary>각 축 -1~1. 위가 음수.</summary>
    Vector2 Direction { get; }
    bool JumpPressed { get; }
    bool JumpReleased { get; }
}
