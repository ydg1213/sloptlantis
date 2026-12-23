using Godot;

namespace Fisola;

/// <summary>숨을 조금 더 오래 참는다.</summary>
public partial class BreathSkill : Skill
{
    [Export] public BreathComponent Breath { get; set; }
    [Export] public float Seconds = 1f;

    protected override void Grant() => Breath.ChangeMax(Seconds);

    protected override void Revoke() => Breath.ChangeMax(-Seconds);
}
