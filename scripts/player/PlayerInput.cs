using Godot;

namespace Fisola;

/// <summary>키보드, 마우스, 패드 입력을 이동 상태와 공격이 읽는 형태로 바꿔 준다.</summary>
public sealed class PlayerInput : IMovementInput, IAttackInput
{
    private readonly CanvasItem _view;

    /// <param name="view">마우스 위치를 게임 세계의 좌표로 바꿀 때 기준이 되는 노드.</param>
    public PlayerInput(CanvasItem view) => _view = view;

    public Vector2 Direction => Input.GetVector(
        InputSetup.MoveLeft, InputSetup.MoveRight, InputSetup.MoveUp, InputSetup.MoveDown);

    public bool JumpPressed => Input.IsActionJustPressed(InputSetup.Jump);

    public bool JumpReleased => Input.IsActionJustReleased(InputSetup.Jump);

    public bool AttackPressed => Input.IsActionJustPressed(InputSetup.Attack);

    public bool AttackHeld => Input.IsActionPressed(InputSetup.Attack);

    public Vector2 AimFrom(Vector2 origin) => _view.GetGlobalMousePosition() - origin;
}
