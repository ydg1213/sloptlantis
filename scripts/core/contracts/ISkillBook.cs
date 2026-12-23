using System.Collections.Generic;

namespace Fisola;

/// <summary>스킬 화면이 읽고 찍는 대상.</summary>
public interface ISkillBook
{
    IReadOnlyList<Skill> Skills { get; }
    int FreePoints { get; }
    /// <summary>찍은 것이 있고 세이브 포인트 가까이에 있는지.</summary>
    bool CanReset { get; }
    /// <summary>찍지 못하는 까닭. 찍을 수 있으면 빈 글.</summary>
    string Obstacle(Skill skill);
    bool TryLearn(Skill skill);
    /// <summary>찍은 노드를 모두 되돌리고 포인트를 돌려받는다.</summary>
    bool TryReset();
}
