namespace Fisola;

/// <summary>충돌 레이어 값. 프로젝트 설정의 레이어 1, 2, 3번에 해당한다.</summary>
public static class PhysicsLayers
{
    public const uint World = 1;
    public const uint Player = 2;
    public const uint Enemy = 4;
    /// <summary>물방울 탄에 맞는 장치.</summary>
    public const uint Shootable = 8;
    /// <summary>물처럼 플레이어와 적을 모두 감지하는 영역의 마스크.</summary>
    public const uint Bodies = Player | Enemy;
}
