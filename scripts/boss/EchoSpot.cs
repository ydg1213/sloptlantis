using Godot;

namespace Fisola;

/// <summary>에코 소나가 닿은 것을 알려 주는 자리. 놀라거나 정체가 드러나는 보스에게 붙인다. 노드 위치가 가운데다.</summary>
public partial class EchoSpot : Node2D, IEchoRevealable
{
    [Signal] public delegate void HeardEventHandler();

    [Export] public Vector2 Size = new(60f, 40f);

    public Rect2 EchoBounds => new(GlobalPosition - Size / 2f, Size);

    public override void _Ready() => AddToGroup(Groups.EchoRevealable);

    public void Reveal() => EmitSignal(SignalName.Heard);
}
