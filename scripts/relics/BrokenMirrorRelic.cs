using Godot;

namespace Fisola;

/// <summary>쓰러질 피해를 한 번 대신 받는다. 세이브 포인트에서 쉬거나 부활하면 다시 이어 붙는다.</summary>
public partial class BrokenMirrorRelic : Charm
{
    [Export] public Node2D Body { get; set; }
    [Export] public HealthComponent Health { get; set; }
    [Export] public Color Color = new(0.8f, 0.95f, 1f);

    private bool _whole = true;

    public override void _Ready()
    {
        Health.Restored += Mend;
        Health.Rescued += Shatter;
    }

    // 깨진 채로 뺐다가 다시 끼워도 되살아나지 않는다.
    protected override void OnEquipped() => Health.Rescue = _whole;

    protected override void OnUnequipped() => Health.Rescue = false;

    private void Mend()
    {
        _whole = true;
        Health.Rescue = Equipped;
    }

    private void Shatter()
    {
        _whole = false;
        EffectArt.Leave(Body, "ring_body", Body.GlobalPosition, Color, 0.9f);
        Splash.Burst(Body, Vector2.Up, 40, 150f, Color, gravity: 120f, spread: 180f);
    }
}
