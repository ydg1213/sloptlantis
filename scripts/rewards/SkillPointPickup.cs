namespace Fisola;

/// <summary>스킬포인트 하나. 주웠다는 이름표가 곧 포인트이고, 알림은 SkillTree가 띄운다.</summary>
public partial class SkillPointPickup : Pickup
{
    protected override bool Give(ICollector collector) => true;
}
