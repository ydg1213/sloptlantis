namespace Fisola;

/// <summary>곧 공격한다는 신호를 내는 것. ThreatFlash가 읽어서 몸을 번쩍이게 한다.</summary>
public interface IThreat
{
    bool IsThreatening { get; }
}
