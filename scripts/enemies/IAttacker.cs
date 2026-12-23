namespace Fisola;

/// <summary>지금 공격하는 중인지 알려 주는 것. MonsterAnimator가 읽어서 공격 동작을 보여 준다.</summary>
public interface IAttacker
{
    bool IsAttacking { get; }
}
