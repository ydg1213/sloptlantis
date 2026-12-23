using System.Linq;
using Godot;

namespace Fisola;

/// <summary>일각고래 기사. 피솔라와 숨구멍을 나눠 쓰다가, 체력이 절반이 되면 하나를 얼려 막아 숨 참기 싸움으로 만든다.</summary>
public partial class KnightPhase : SerpentPhase
{
    [Export] public SharedAir[] Holes { get; set; } = System.Array.Empty<SharedAir>();
    [Export] public float FreezeTime = 1.3f;

    private Tween _freezing;

    public override void Restart()
    {
        base.Restart();
        _freezing?.Kill();
        foreach (var hole in Holes)
            hole.SetCovered(false);
    }

    protected override float Enrage()
    {
        _freezing = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        _freezing.TweenInterval(0.05f);
        _freezing.TweenCallback(Callable.From(() =>
        {
            Body.Relax();
            Body.Push(Vector2.Zero);
            Body.Pose = "guard";
        }));
        _freezing.TweenInterval(FreezeTime * 0.5f);
        _freezing.TweenCallback(Callable.From(FreezeOne));
        _freezing.TweenInterval(FreezeTime * 0.4f);
        _freezing.TweenCallback(Callable.From(Body.Relax));
        return FreezeTime;
    }

    /// <summary>플레이어에게 가까운 숨구멍을 막는다.</summary>
    private void FreezeOne()
    {
        var chosen = Holes.MinBy(hole => hole.GlobalPosition.DistanceTo(Stage.PlayerPosition));
        chosen?.SetCovered(true);
        Stage.Shake(4f, 0.3f);
        Stage.Place(new ShockRing { Radius = 120f, Color = new Color(0.7f, 0.92f, 1f) }, Body.GlobalPosition);
    }

    protected override void Fall()
    {
        base.Fall();
        Body.Pose = "defeated";
        foreach (var hole in Holes)
            hole.SetCovered(false);
    }
}
