using Godot;

namespace Fisola;

/// <summary>겉모습(애니메이션)이 읽어 가는 움직임 상태. 읽기 전용.</summary>
public interface IMotionStatus
{
    bool IsSwimming { get; }
    bool IsGrounded { get; }
    /// <summary>쓰러져 있어 아무것도 할 수 없는지.</summary>
    bool IsDown { get; }
    Vector2 Velocity { get; }

    /// <summary>이동보다 먼저 보여 줄 동작(공격, 피격, 쓰러짐). 없으면 빈 이름.</summary>
    StringName ActionAnimation { get; }

    /// <summary>같은 동작을 다시 시작할 때마다 바뀌는 번호. 값이 바뀌면 처음부터 재생한다.</summary>
    int ActionSerial { get; }

    /// <summary>그 동작을 보여 줄 때 몸을 기울일 각도(라디안).</summary>
    float ActionTilt => 0f;
}
