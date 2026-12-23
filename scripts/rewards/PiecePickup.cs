using Godot;

namespace Fisola;

/// <summary>체력 조개나 폐활량 조개 조각.</summary>
public partial class PiecePickup : Pickup
{
    [Export] public PieceKind Kind = PieceKind.Health;

    protected override bool Give(ICollector collector)
    {
        collector.AddPiece(Kind);
        return true;
    }
}
