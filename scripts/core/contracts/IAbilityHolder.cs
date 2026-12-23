using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>능력을 얻었는지 물어볼 수 있는 대상. 수압이나 독 장막이 길을 열어 줄지 정할 때 쓴다.</summary>
public interface IAbilityHolder
{
    /// <summary>아직 얻지 못한 것도 들어 있고 Unlocked로 구분한다.</summary>
    IReadOnlyList<Ability> Abilities { get; }
    bool HasAbility(StringName abilityName);
}
