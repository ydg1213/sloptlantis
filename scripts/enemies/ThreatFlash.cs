using System.Linq;
using Godot;

namespace Fisola;

/// <summary>같은 적에 붙은 부품이 공격 신호를 내면 그림을 붉게 번쩍인다. 투명도는 건드리지 않는다.</summary>
public partial class ThreatFlash : Node
{
    [Export] public CanvasItem Target { get; set; }
    [Export] public Color FlashColor = new(2.2f, 0.7f, 0.7f);
    [Export] public float Interval = 0.07f;

    private IThreat[] _threats = System.Array.Empty<IThreat>();
    private float _time;

    public override void _Ready() => _threats = GetParent().GetChildren().OfType<IThreat>().ToArray();

    public override void _Process(double delta)
    {
        _time += (float)delta;
        bool lit = _threats.Any(threat => threat.IsThreatening) && Mathf.PosMod(_time, Interval * 2f) < Interval;
        var color = lit ? FlashColor : Colors.White;
        color.A = Target.Modulate.A;
        Target.Modulate = color;
    }
}
