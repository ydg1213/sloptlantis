using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 구역과 구역을 잇는 길의 끝. ICrosser가 닿으면 Outward 쪽으로 그대로 나아가 화면 밖으로 사라지고,
/// 이름이 TargetId인 길의 바깥쪽에서 이어서 들어온다. 노드 위치가 닿는 범위의 가운데다.
/// </summary>
[Tool]
public partial class ZonePassage : Area2D
{
    [Export] public string PassageId = "";
    [Export] public string TargetId = "";
    [Export] public CrossingWay Way = CrossingWay.Walk;
    /// <summary>구역 바깥을 향하는 방향.</summary>
    [Export] public Vector2 Outward = Vector2.Right;
    [Export] public Vector2 Size = new(32f, 64f);
    /// <summary>이 길로 들어온 뒤 설 자리(가운데에서 잰 거리).</summary>
    [Export] public Vector2 ArrivalOffset = new(-120f, 0f);

    public Vector2 ArrivalPoint => GlobalPosition + ArrivalOffset;

    public override void _Ready()
    {
        AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = Size } });
        if (Engine.IsEditorHint())
            return;
        AddToGroup(Groups.ZonePassages);
        CollisionMask = PhysicsLayers.Player;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Engine.IsEditorHint() || !HasOverlappingBodies())
            return;
        foreach (var body in GetOverlappingBodies())
            TryCross(body);
    }

    private void TryCross(Node2D body)
    {
        if (body is not ICrosser { IsCrossing: false } crosser || body is IMotionStatus { IsDown: true })
            return;
        // 멀리 옮겨진 직후에는 닿은 목록에 잠깐 남아 있을 수 있다.
        if (!new Rect2(-Size / 2f, Size).Grow(16f).HasPoint(ToLocal(body.GlobalPosition)))
            return;
        // 물속에서는 가만히 있어도 떠오르므로, 그쪽으로 헤엄칠 때만 넘어간다.
        if (body is IMotionStatus { IsSwimming: true } && crosser.Heading.Dot(Outward) <= 0.1f)
            return;
        var target = GetTree().GetNodesInGroup(Groups.ZonePassages).OfType<ZonePassage>().FirstOrDefault(p => p.PassageId == TargetId);
        if (target == null)
        {
            GD.PushWarning($"구역의 길 {PassageId}: 이어질 길 {TargetId}을(를) 찾지 못했습니다.");
            return;
        }
        crosser.BeginCrossing();
        Leave(body, crosser, target);
    }

    private void Leave(Node2D body, ICrosser crosser, ZonePassage target)
    {
        var style = CrossingStyle.For(Way);
        var from = body.GlobalPosition;
        var to = from + Outward * style.Distance;
        // 좁은 길 한가운데로 모이며 나간다. 걷는 길은 발이 땅에 붙어 있도록 높이를 바꾸지 않는다.
        if (Mathf.Abs(Outward.Y) > 0.5f)
            to.X = GlobalPosition.X;
        Splash.Burst(body, -Outward, style.GrainAmount, style.GrainSpeed, style.Grain);

        ScreenWipe.Run(body, Outward, style.LeaveTime, style.EnterTime * 0.6f, () => target.Arrive(body, crosser, style, Outward));
        Travel(body, crosser, style, style.LeaveTime, t => from.Lerp(to, t));
    }

    /// <summary>바깥쪽에서 이 길을 지나 안으로 들어온다.</summary>
    private void Arrive(Node2D body, ICrosser crosser, CrossingStyle style, Vector2 heading)
    {
        var to = ArrivalPoint;
        bool vertical = Mathf.Abs(Outward.Y) > 0.5f;
        var from = vertical
            ? GlobalPosition + Outward * 30f
            : new Vector2(GlobalPosition.X + Outward.X * 24f, to.Y);
        // 바닥 구멍으로 올라올 때는 구멍 위로 솟았다가 옆 땅에 내려선다.
        bool overLip = vertical && Mathf.Abs(to.X - GlobalPosition.X) > 16f;
        var top = new Vector2(GlobalPosition.X, to.Y - 44f);
        Vector2 Path(float t) => overLip ? from.Lerp(top, t).Lerp(top.Lerp(to, t), t) : from.Lerp(to, t);

        crosser.CarryTo(from, heading, style.OnFoot);
        Travel(body, crosser, style, style.EnterTime, Path).Finished += () =>
        {
            Splash.Burst(body, -heading, style.GrainAmount / 2, style.GrainSpeed * 0.6f, style.Grain);
            crosser.EndCrossing(overLip ? Vector2.Zero : heading * style.SpeedAfter);
        };
    }

    private Tween Travel(Node2D body, ICrosser crosser, CrossingStyle style, float time, System.Func<float, Vector2> path)
    {
        var tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.TweenMethod(Callable.From<float>(t =>
        {
            var next = path(t);
            var velocity = (next - body.GlobalPosition) / (float)GetPhysicsProcessDeltaTime();
            crosser.CarryTo(next, velocity.LimitLength(400f), style.OnFoot);
        }), 0f, 1f, time).SetTrans(style.Curve).SetEase(style.Ease);
        return tween;
    }

    public override void _Draw()
    {
        if (Engine.IsEditorHint())
            DrawRect(new Rect2(-Size / 2f, Size), Colors.Magenta, false, 2f);
    }
}
