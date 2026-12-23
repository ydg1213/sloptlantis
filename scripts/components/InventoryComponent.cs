using Godot;

namespace Fisola;

/// <summary>조개 화폐와 조각 개수만 기억한다. 조각이 다 모이면 신호를 보낸다.</summary>
public partial class InventoryComponent : Node, IReadOnlyInventory
{
    [Signal] public delegate void UpgradeCompletedEventHandler(int pieceKind);

    /// <summary>조각 몇 개로 최대치가 한 번 오르는지.</summary>
    [Export] public int PiecesPerUpgrade { get; set; } = 4;

    /// <summary>주운 조개에 더 얹어 주는 비율. 0.05면 스무 개마다 하나.</summary>
    public float BonusRate { get; set; }

    public int Shells { get; private set; }
    public int HealthPieces { get; private set; }
    public int BreathPieces { get; private set; }

    private float _towardBonus;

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
        _towardBonus += amount * BonusRate;
        int bonus = Mathf.FloorToInt(_towardBonus + 0.001f);
        Shells += bonus;
        _towardBonus -= bonus;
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
