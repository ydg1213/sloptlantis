using Godot;

namespace Fisola;

/// <summary>구역을 넘어가는 방식. ZonePassage마다 하나를 고른다.</summary>
public enum CrossingWay { Walk, Leap, Climb, Fall, Swim, Rush, Sink, Rise }

/// <summary>넘어가는 방식 하나의 빠르기, 거리, 알갱이 효과. 새 방식은 표에 한 줄을 더하면 된다.</summary>
public sealed record CrossingStyle(float LeaveTime, float EnterTime, float Distance, Tween.TransitionType Curve, Tween.EaseType Ease,
    bool OnFoot, float SpeedAfter, Color Grain, int GrainAmount, float GrainSpeed)
{
    private static readonly Color Dust = new(0.85f, 0.78f, 0.62f, 0.8f);
    private static readonly Color Drops = new(0.65f, 0.9f, 1f, 0.9f);
    private static readonly Color Bubbles = new(0.85f, 0.97f, 1f, 0.7f);
    private static readonly Color Pebbles = new(0.6f, 0.55f, 0.5f, 0.9f);

    public static CrossingStyle For(CrossingWay way) => way switch
    {
        // 걸어서 화면 밖으로 나가고 반대쪽에서 걸어 들어온다.
        CrossingWay.Walk => new(0.45f, 0.75f, 48f, Tween.TransitionType.Linear, Tween.EaseType.InOut, true, 0f, Dust, 6, 25f),
        // 물줄기를 뿜으며 솟구쳐, 위쪽 구역의 바닥 구멍으로 튀어나온다.
        CrossingWay.Leap => new(0.4f, 0.6f, 90f, Tween.TransitionType.Quad, Tween.EaseType.Out, false, 0f, Drops, 34, 150f),
        // 벽을 짚고 조금씩 올라간다.
        CrossingWay.Climb => new(0.8f, 0.8f, 44f, Tween.TransitionType.Linear, Tween.EaseType.InOut, false, 0f, Pebbles, 8, 40f),
        // 점점 빨라지며 떨어지고, 떨어지던 힘 그대로 나온다.
        CrossingWay.Fall => new(0.45f, 0.45f, 110f, Tween.TransitionType.Quad, Tween.EaseType.In, false, 200f, Dust, 14, 90f),
        // 거품을 남기며 헤엄쳐 간다.
        CrossingWay.Swim => new(0.55f, 0.7f, 52f, Tween.TransitionType.Sine, Tween.EaseType.InOut, false, 60f, Bubbles, 14, 45f),
        // 해류를 뚫고 돌진한다.
        CrossingWay.Rush => new(0.22f, 0.35f, 120f, Tween.TransitionType.Quad, Tween.EaseType.Out, false, 140f, Bubbles, 40, 220f),
        // 깊은 곳으로 천천히 가라앉는다.
        CrossingWay.Sink => new(1f, 1f, 60f, Tween.TransitionType.Sine, Tween.EaseType.InOut, false, 20f, Bubbles, 20, 60f),
        // 천천히 떠오른다.
        _ => new(0.8f, 0.9f, 60f, Tween.TransitionType.Sine, Tween.EaseType.InOut, false, 30f, Bubbles, 20, 50f),
    };
}
