using Godot;

namespace Fisola;

/// <summary>열려 있는 동안 게임을 멈추는 화면의 공통 부분. 지도, 인벤토리, 메뉴가 상속하고, 한 번에 하나만 열린다.</summary>
public abstract partial class PausingScreen : CanvasLayer
{
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;
    }

    /// <summary>다른 화면이 이미 멈춰 둔 상태이거나 플레이어가 쓰러진 동안에는 열지 않고 false.</summary>
    protected bool TryOpen()
    {
        if (GetTree().Paused || GetTree().GetFirstNodeInGroup(Groups.Player) is not IMotionStatus { IsDown: false })
            return false;
        GetTree().Paused = true;
        Visible = true;
        return true;
    }

    protected void Close()
    {
        Visible = false;
        GetTree().Paused = false;
    }
}
