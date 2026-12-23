using Godot;

namespace Fisola;

/// <summary>처음부터 할 줄 아는 것. 줄기의 시작점이 된다.</summary>
public partial class InnateSkill : Skill
{
    public override bool IsInnate => true;
    public override bool IsMain => true;

    public override void _Ready() => Learn();

    protected override void Grant() { }

    protected override void Revoke() { }
}
