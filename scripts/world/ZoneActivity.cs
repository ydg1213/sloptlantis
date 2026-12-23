using System.Linq;
using Godot;

namespace Fisola;

/// <summary>플레이어가 없는 구역의 적과, 같은 구역이라도 화면에서 먼 적을 재워 둔다. 구역이 많아져도 게임이 느려지지 않게 한다.</summary>
public partial class ZoneActivity : Node
{
    /// <summary>구역 장면에서 재울 묶음의 이름.</summary>
    [Export] public string SleepingBranch = "Enemies";
    [Export] public float Margin = 200f;
    /// <summary>같은 구역에서 이보다 먼 적은 잔다. 화면 너비보다 넉넉해야 한다.</summary>
    [Export] public float WakeDistance = 520f;

    private int _frame;

    public override void _PhysicsProcess(double delta)
    {
        if (_frame++ % 15 != 0 || GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player)
            return;
        foreach (var zone in GetTree().GetNodesInGroup(Groups.Zones).OfType<ZoneArea>())
        {
            if (zone.Owner?.GetNodeOrNull(SleepingBranch) is not { } branch)
                continue;
            var mode = zone.Bounds.Grow(Margin).HasPoint(player.GlobalPosition) ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
            if (branch.ProcessMode != mode)
                branch.ProcessMode = mode;
            if (mode != ProcessModeEnum.Inherit)
                continue;
            foreach (var child in branch.GetChildren())
                if (child is ISleeper sleeper && child is Node2D body)
                    sleeper.SetAsleep(body.GlobalPosition.DistanceTo(player.GlobalPosition) > WakeDistance);
        }
    }
}
