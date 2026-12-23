using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>쓰러진 갑주의 사내를 크라켄의 팔이 휘감아 들어 올리고, 사내가 크라켄의 얼굴과 하나가 되는 장면.</summary>
public partial class FusionEntrance : BossEntrance
{
    [Export] public DuelPhase Host { get; set; }
    [Export] public KrakenPhase Kraken { get; set; }
    [Export] public Texture2D ArmTexture { get; set; }
    [Export] public StringName KneelPose = "fallen";
    [Export] public StringName EmbracePose = "embrace";
    [Export] public Color Glow = new(1.3f, 2f, 2.8f);

    private readonly List<GraspingArm> _arms = new();
    private StageActor _man;
    private Vector2 _from;

    protected override void Perform(Tween tween)
    {
        _man = StageActor.Of(Host.Fighter, KneelPose);
        AddChild(_man);
        _man.GlobalPosition = _from = Host.Fighter.GlobalPosition;
        Host.Vanish();

        // 땅이 울리고 등 뒤에서 크라켄이 올라온다.
        tween.TweenCallback(Callable.From(() =>
        {
            Kraken.Appear();
            Stage.Shake(3f, 2.2f);
        }));
        tween.TweenInterval(0.4f);
        tween.TweenProperty(Kraken, "Shade", 1f, 0.6f);
        tween.TweenCallback(Callable.From(() =>
        {
            _man.Pose = EmbracePose;
            _man.Face(Stage.PlayerPosition.X);
        }));
        tween.TweenInterval(0.45f);

        // 팔들이 차례로 솟아 사내를 휘감는다.
        float[] roots = { -58f, 62f, -30f, 36f };
        foreach (float root in roots)
            tween.TweenCallback(Callable.From(() => Reach(root)));
        for (int i = 0; i < roots.Length; i++)
        {
            int arm = i;
            var grow = i == 0 ? tween : tween.Parallel();
            grow.TweenMethod(Callable.From<float>(grown => _arms[arm].Grown = grown), 0f, 1f, 0.5f)
                .SetDelay(i * 0.11f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
        tween.TweenCallback(Callable.From(() => Stage.Shake(3f, 0.3f)));
        tween.TweenInterval(0.35f);

        // 살짝 내려앉았다가 크라켄의 얼굴로 끌려 올라가며 빛으로 변한다.
        tween.TweenMethod(Callable.From<float>(Lift), 0f, -0.05f, 0.22f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => _man.Trailing = true));
        tween.TweenMethod(Callable.From<float>(Lift), -0.05f, 1f, 0.85f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        tween.Parallel().TweenProperty(_man, "modulate", Glow, 0.85f).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(Unite));
        for (int i = 0; i < roots.Length; i++)
        {
            int arm = i;
            var shrink = i == 0 ? tween : tween.Parallel();
            shrink.TweenMethod(Callable.From<float>(grown => _arms[arm].Grown = grown), 1f, 0f, 0.55f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        }
        tween.TweenInterval(0.5f);
    }

    private void Reach(float root)
    {
        var from = new Vector2(_from.X + root, Stage.Floor + 6f);
        var arm = new GraspingArm
        {
            Texture = ArmTexture,
            Root = from,
            Goal = _man.GlobalPosition + new Vector2(0f, 6f + _arms.Count * 5f),
            Bow = Mathf.Sign(root) * (34f + _arms.Count * 5f),
            ZIndex = _arms.Count % 2 == 0 ? 3 : 1,
        };
        _arms.Add(arm);
        AddChild(arm);
        Stage.Dust(from.X, 0f, 12, 120f);
    }

    private void Lift(float t)
    {
        var goal = Kraken.CorePosition;
        // 곧게 가지 않고 위로 부풀며 끌려간다.
        _man.GlobalPosition = _from.Lerp(goal, t) - new Vector2(0f, Mathf.Sin(Mathf.Clamp(t, 0f, 1f) * Mathf.Pi) * 22f);
        for (int i = 0; i < _arms.Count; i++)
            _arms[i].Goal = _man.GlobalPosition + new Vector2(0f, 6f + i * 5f);
    }

    private void Unite()
    {
        Kraken.Shade = 0f;
        Kraken.TakeIn(_man.Sprite.FlipH);
        _man.QueueFree();
        _man = null;
        Stage.Shake(8f, 0.8f);
        Stage.Place(new ShockRing { Color = new Color(0.55f, 0.95f, 1f) }, Kraken.CorePosition);
        Splash.Burst(this, Vector2.Up, 40, 190f, new Color(0.5f, 0.95f, 1f), 0f, 0f, 180f, Kraken.CorePosition);
    }

    protected override void Clear()
    {
        _man?.QueueFree();
        _man = null;
        foreach (var arm in _arms)
            arm.QueueFree();
        _arms.Clear();
    }
}
