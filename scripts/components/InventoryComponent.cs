using Godot;

namespace Fisola;

/// <summary>조개 화폐와 조각 개수만 기억한다. 조각이 다 모이면 신호를 보낸다.</summary>
public partial class InventoryComponent : Node, IReadOnlyInventory
{
    [Signal] public delegate void UpgradeCompletedEventHandler(int pieceKind);

    /// <summary>조각 몇 개로 최대치가 한 번 오르는지.</summary>
    [Export] public int PiecesPerUpgrade { get; set; } = 4;

    /// <summary>조개를 이만큼 주울 때마다 하나를 더 얻는다. 0이면 없음.</summary>
    public int ShellsPerBonus { get; set; }

    public int Shells { get; private set; }
    public int HealthPieces { get; private set; }
    public int BreathPieces { get; private set; }

    private int _towardBonus;

    /// <summary>저장된 개수로 되돌린다. 이미 끝난 강화의 신호는 다시 보내지 않는다.</summary>
    public void Restore(int shells, int healthPieces, int breathPieces)
    {
        Shells = shells;
        HealthPieces = healthPieces;
        BreathPieces = breathPieces;
    }

    public void AddShells(int amount)
    {
        if (amount <= 0)
            return;
        Shells += amount;
        if (ShellsPerBonus <= 0)
            return;
        _towardBonus += amount;
        Shells += _towardBonus / ShellsPerBonus;
        _towardBonus %= ShellsPerBonus;
    }

    /// <summary>조개가 모자라면 아무것도 쓰지 않고 false.</summary>
    public bool TrySpendShells(int amount)
    {
        if (amount < 0 || Shells < amount)
            return false;
        Shells -= amount;
        return true;
    }

    public void AddPiece(PieceKind kind)
    {
        int count = kind == PieceKind.Health ? ++HealthPieces : ++BreathPieces;
        if (count % PiecesPerUpgrade == 0)
            EmitSignal(SignalName.UpgradeCompleted, (int)kind);
    }
}
