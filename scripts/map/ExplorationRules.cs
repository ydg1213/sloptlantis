using Godot;

namespace Fisola;

/// <summary>
/// 탐험도 계산 방식. 보스 하나가 정해진 몫을 가져가고, 남은 몫을 본 구간과 수집요소가 나눠 갖는다.
/// </summary>
[GlobalClass]
public partial class ExplorationRules : Resource
{
    /// <summary>보스 하나를 쓰러뜨리면 오르는 탐험도(%).</summary>
    [Export] public float PercentPerBoss = 10f;
    /// <summary>남은 몫을 나누는 비율. 5:3이면 보스가 둘인 구역에서 본 구간 50%, 수집요소 30%가 된다.</summary>
    [Export] public float SeenWeight = 5f;
    [Export] public float CollectibleWeight = 3f;

    public float Percent(float seenRatio, int collected, int collectibles, int bossesCleared, int bosses)
    {
        float rest = Mathf.Max(0f, 100f - PercentPerBoss * bosses);
        float collectibleWeight = collectibles > 0 ? CollectibleWeight : 0f;
        float collectedRatio = collectibles > 0 ? collected / (float)collectibles : 0f;
        float explored = (seenRatio * SeenWeight + collectedRatio * collectibleWeight) / (SeenWeight + collectibleWeight);
        return PercentPerBoss * bossesCleared + rest * explored;
    }
}
