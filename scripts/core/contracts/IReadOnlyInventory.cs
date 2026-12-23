namespace Fisola;

/// <summary>가진 것을 읽기만 하는 쪽(UI 등)에 보여 주는 면.</summary>
public interface IReadOnlyInventory
{
    int Shells { get; }
    int HealthPieces { get; }
    int BreathPieces { get; }
    int PiecesPerUpgrade { get; }
}
