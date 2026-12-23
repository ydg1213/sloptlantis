using System.Linq;
using Godot;

namespace Fisola;

/// <summary>열수공의 관벌레 군주. 쉬는 동안에는 구멍 속에 숨어 있고, 기술을 쓸 때만 나온다.</summary>
public partial class VentPhase : BossPhase, IFarewell
{
    [Export] public VentWorm Worm { get; set; }
    /// <summary>격노한 뒤 함께 나오는 가짜들.</summary>
    [Export] public VentWorm[] Decoys { get; set; } = System.Array.Empty<VentWorm>();
    [Export] public Vent[] Vents { get; set; } = System.Array.Empty<Vent>();

    private Tween _tween;

    public override void _Ready()
    {
        base._Ready();
        foreach (var decoy in Decoys)
            decoy.SetFake(true);
    }

    public override void Appear()
    {
        if (Visible)
            return;
        Visible = true;
        Worm.Emerge(Vents[Vents.Length / 2]);
    }

    public override void Restart()
    {
        base.Restart();
        _tween?.Kill();
        Visible = false;
        foreach (var worm in Decoys.Append(Worm))
        {
            worm.Relax();
            worm.Vanish();
        }
        foreach (var vent in Vents)
            vent.Restore();
    }

    /// <summary>싸우기 전에는 머리를 내밀고 살피고, 싸움 중에 쉴 때는 들어가 숨는다.</summary>
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (Visible && !Fighting && Worm.IsOut && !Health.IsDepleted)
            Worm.Reach(Worm.Home.Mouth + new Vector2(0f, -46f), 90f, (float)delta);
    }

    protected override void Idle(float delta)
    {
        if (Worm.IsOut)
            Worm.Withdraw(260f, delta);
    }

    protected override float Enrage()
    {
        _tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        _tween.TweenInterval(0.05f);
        _tween.TweenCallback(Callable.From(() => Roar(true)));
        _tween.TweenInterval(1.1f);
        _tween.TweenCallback(Callable.From(() => Roar(false)));
        return 1.2f;
    }

    private void Roar(bool on)
    {
        foreach (var vent in Vents)
            vent.Stirring = on ? 1f : 0f;
        if (!on)
            return;
        if (!Worm.IsOut)
            Worm.Emerge(Vents.FirstOrDefault(vent => !vent.Blocked) ?? Vents[0]);
        Worm.Relax();
        Worm.Pose = "open";
        Stage.Shake(6f, 1f);
    }

    protected override void Fall()
    {
        if (!Worm.IsOut)
            Worm.Emerge(Vents.FirstOrDefault(vent => !vent.Blocked) ?? Vents[0]);
        foreach (var decoy in Decoys)
            decoy.Vanish();
        foreach (var vent in Vents)
            vent.Stirring = 0f;
        Worm.Relax();
        Worm.Pose = "stunned";
        // 힘이 빠져 옆으로 늘어진다.
        var from = Worm.HeadPosition;
        var to = Worm.Home.Mouth + new Vector2(from.X < Worm.Home.Mouth.X ? -46f : 46f, 8f);
        _tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        _tween.TweenMethod(Callable.From<float>(t => Worm.Reach(from.Lerp(to, t), 9999f, 1f)), 0f, 1f, 1.1f)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        Splash.Burst(this, Vector2.Up, 40, 120f, new Color(1f, 0.6f, 0.55f), 0f, -60f, 180f, from);
    }

    public void Leave()
    {
        if (!Visible)
            return;
        _tween?.Kill();
        _tween = CreateTween();
        _tween.TweenProperty(Worm, "modulate:a", 0f, 1.6f);
        _tween.TweenCallback(Callable.From(Worm.Vanish));
    }
}
