using Godot;

namespace Fisola;

/// <summary>게임 전체 장면의 루트. 구역들이 준비되기 전에 설정과 입력을 준비하는 일만 한다.</summary>
public partial class GameRoot : Node2D
{
    public override void _EnterTree() => GameSettings.EnsureLoaded();
}
