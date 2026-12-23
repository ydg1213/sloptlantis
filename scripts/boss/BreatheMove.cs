using System.Linq;
using Godot;

namespace Fisola;

/// <summary>기사도 숨을 쉬어야 한다. 열려 있는 숨구멍으로 가서 잠시 머문다. 때리기 좋은 틈이다.</summary>
public partial class BreatheMove : BossMove
{
    [Export] public SwimmerBody Body { get; set; }
    [Export] public SharedAir[] Holes { get; set; } = System.Array.Empty<SharedAir>();
    [Export] public float Speed = 150f;
    [Export] public float TravelTime = 3f;
    [Export] public float StayTime = 1.5f;

    private Vector2 _goal;
    private float _arrived;

    protected override void OnBegin()
    {
        _arrived = -1f;
        Body.Pose = "closed";
        _goal = Holes.Where(hole => !hole.Covered).Select(hole => hole.GlobalPosition).DefaultIfEmpty(Stage.Arena.GetCenter())
            .MinBy(at => at.DistanceTo(Body.GlobalPosition));
    }

    protected override bool Step(float delta)
    {
        if (_arrived < 0f)
        {
            Body.Steer(_goal, Speed, 4.5f, delta);
            if (Body.GlobalPosition.DistanceTo(_goal) < 24f || Time > TravelTime)
                _arrived = Time;
            return false;
        }
        Body.Push(Body.Velocity.MoveToward(Vector2.Zero, 300f * delta));
        for (int i = 0; i < 3; i++)
        {
            if (Passed(_arrived + 0.2f + i * 0.45f))
                Splash.Burst(Body, Vector2.Up, 8, 50f, new Color(0.85f, 0.97f, 1f), 0f, -60f, 60f);
        }
        return Time > _arrived + StayTime;
    }

    public override void Cancel() => Body.Relax();
}
