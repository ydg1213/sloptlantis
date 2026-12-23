using Godot;

namespace Fisola;

/// <summary>가만히 있으면 껍데기를 두른다. 껍데기는 움직여도 남아 있다가 다음에 맞을 때 대신 깨진다.</summary>
public partial class HermitShellRelic : StillnessCharm
{
    [Export] public HealthComponent Health { get; set; }
    /// <summary>껍데기가 깨진 뒤 다시 두를 수 있을 때까지(초).</summary>
    [Export] public float Recovery = 8f;
    [Export] public Color Color = new(1f, 0.75f, 0.5f);

    private float _wait;

    public override void _Ready() => Health.ShieldBroken += () => _wait = Recovery;

    public override void _PhysicsProcess(double delta)
    {
        _wait = Mathf.Max(0f, _wait - (float)delta);
        base._PhysicsProcess(delta);
    }

    protected override void OnUnequipped() => Health.Shielded = false;

    protected override void OnStill()
    {
        if (Health.Shielded || _wait > 0f)
            return;
        Health.Shielded = true;
        EffectArt.Leave(Body, "ring_body", Body.GlobalPosition, Color, 0.35f);
    }
}
