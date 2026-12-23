using System.Collections.Generic;

namespace Fisola;

/// <summary>장신구를 가진 대상. 아직 얻지 못한 것도 목록에 들어 있고 Owned로 구분한다.</summary>
public interface ICharmHolder
{
    IReadOnlyList<Charm> Charms { get; }
    /// <summary>한 번에 장착할 수 있는 수.</summary>
    int SlotsFor(CharmKind kind);
    /// <summary>빈 칸이 없거나 아직 얻지 않았으면 false.</summary>
    bool TryEquip(Charm charm);
    void Unequip(Charm charm);
}
