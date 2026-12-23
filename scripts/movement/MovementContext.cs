using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 이동 상태와 능력이 함께 쓰는 값 묶음. 몸, 물 감지, 입력, 능력 목록을 담는다.
/// 이동 상태는 Player 클래스를 모르고 이 묶음만 보므로 적에게도 그대로 쓸 수 있다.
/// </summary>
public sealed class MovementContext
{
    public MovementContext(CharacterBody2D body, WaterSensor water, IMovementInput input, IReadOnlyList<Ability> abilities)
    {
        Body = body;
        Water = water;
        Input = input;
        Abilities = abilities;
    }

    public CharacterBody2D Body { get; }
    public WaterSensor Water { get; }
    public IMovementInput Input { get; }
    public IReadOnlyList<Ability> Abilities { get; }

    /// <summary>지금 몸이 물속에 있는지.</summary>
    public bool IsSwimming => Water.IsBelowSurface(Body.GlobalPosition.Y);

    /// <summary>몸을 떠미는 해류의 속도. 해류 밖이면 0이다.</summary>
    public Vector2 Flow { get; set; }

    /// <summary>이 시간 동안은 점프 키를 떼도 상승이 끊기지 않는다(수면 점프 등).</summary>
    public float JumpCutLockTime { get; set; }
}
