using Godot;

namespace Fisola;

/// <summary>모으면 최대치가 오르는 조각의 종류.</summary>
public enum PieceKind { Health, Breath }

/// <summary>보상을 주울 수 있는 대상. 적은 구현하지 않는다.</summary>
public interface ICollector
{
    void AddShells(int amount);
    void AddPiece(PieceKind kind);
    /// <summary>이름이 같은 능력의 구슬을 갖는다. 쓰려면 스킬 화면에서 열어야 한다. 그런 능력이 없으면 false.</summary>
    bool FindAbility(StringName abilityName);
    /// <summary>이름이 같은 장신구를 갖는다. 그런 장신구가 없으면 null.</summary>
    Charm AddCharm(StringName charmName);
}
