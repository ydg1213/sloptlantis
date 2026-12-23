using Godot;

namespace Fisola;

/// <summary>
/// 시험용 방의 루트. 설정과 입력을 준비하는 일만 한다.
/// </summary>
public partial class TestRoom : Node2D
{
    public override void _EnterTree()
    {
        GameSettings.EnsureLoaded();
    }
}
