using Godot;

namespace Fisola;

/// <summary>
/// 배경을 가득 채운 기계 크라켄. 배경 그림의 얼굴(Face)을 때릴 수 있다.
/// 쓰러지면 부서진 모습으로 가라앉아 다음 페이즈의 배경으로 남는다.
/// </summary>
public partial class KrakenPhase : BossPhase, IFarewell
{
    /// <summary>그림과 얼굴 판정을 함께 담은 노드. 숨 쉬듯 천천히 흔들린다.</summary>
    [Export] public Node2D Figure { get; set; }
    [Export] public Sprite2D Picture { get; set; }
    [Export] public BossHurtbox Face { get; set; }
    [Export] public CanvasItem Darkness { get; set; }
    [Export] public Texture2D WholeTexture { get; set; }
    [Export] public Texture2D BrokenTexture { get; set; }
    /// <summary>온전한 그림이 담은 장면 수(가로, 세로). 차례로 보여 주면 촉수가 꿈틀거린다.</summary>
    [Export] public Vector2I WholeFrames = Vector2I.One;
    [Export] public float FramesPerSecond = 7f;
    [Export] public float Sway = 3f;
    [Export] public float RiseFrom = 200f;
    [Export] public float RiseTime = 1.8f;
    [Export] public float SunkenBy = 16f;

    /// <summary>하나가 된 사내의 모습. Figure의 자식이며, 빠져들기 시작할 때부터 떨어져 나갈 때까지 보인다.</summary>
    [Export] public AnimatedSprite2D Core { get; set; }
    /// <summary>Core(허리가 묻힌 자리)에서 가슴까지, 빠져들기 전 몸 가운데까지의 거리.</summary>
    [Export] public Vector2 ChestOffset = new(0f, -30f);
    [Export] public Vector2 GateOffset = new(0f, -40f);

    private static readonly StringName Sinking = "sink", Bound = "bound", Hurt = "hurt", Limp = "limp";

    /// <summary>사내가 합쳐지고 떨어져 나오는 자리(전역 좌표).</summary>
    public Vector2 CorePosition => Core.GlobalPosition + ChestOffset;

    /// <summary>사내가 빠져들기 직전에 떠 있는 자리(전역 좌표).</summary>
    public Vector2 GatePosition => Core.GlobalPosition + GateOffset;

    /// <summary>빠져드는 데 걸리는 시간(초).</summary>
    public float SinkTime => (float)(Core.SpriteFrames.GetFrameCount(Sinking) / Core.SpriteFrames.GetAnimationSpeed(Sinking));

    private Tween _tween;
    private Vector2 _rest;
    private float _lift;
    private float _time;
    private float _flash;

    public override void _Ready()
    {
        base._Ready();
        _rest = Figure.Position;
        Face.Struck += _ =>
        {
            _flash = 1f;
            if (!Health.IsDepleted)
                Core.Play(Hurt);
        };
        Core.AnimationFinished += () =>
        {
            if (Core.Animation != Limp)
                Core.Play(Bound);
        };
    }

    public override void Appear()
    {
        if (Visible)
            return;
        Visible = true;
        SetPicture(WholeTexture, WholeFrames);
        Face.SetExposed(true);
        Darkness.Modulate = Colors.Transparent;
        _lift = RiseFrom;
        _tween = CreateTween().SetParallel();
        _tween.TweenProperty(Darkness, "modulate:a", 1f, RiseTime * 0.6f);
        _tween.TweenMethod(Callable.From<float>(value => _lift = value), RiseFrom, 0f, RiseTime)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    /// <summary>앞에 선 인물이 잘 보이도록 0에서 1까지 어둡게 한다.</summary>
    public float Shade { get; set; }

    /// <summary>주름이 벌어지며 사내를 다리부터 삼키기 시작한다.</summary>
    public void TakeIn()
    {
        Core.Visible = true;
        Core.Play(Sinking);
    }

    /// <summary>사내가 완전히 하나가 된 순간 크게 번쩍인다.</summary>
    public void Join() => _flash = 2.5f;

    /// <summary>사내가 떨어져 나간다.</summary>
    public void LetGo()
    {
        Core.Visible = false;
        _flash = 2f;
    }

    /// <summary>한 번 번쩍인다.</summary>
    public void Flare() => _flash = 1f;

    public override void Restart()
    {
        base.Restart();
        Shade = 0f;
        Core.Visible = false;
        _tween?.Kill();
        Visible = false;
        Face.SetExposed(false);
    }

    /// <summary>잔해가 바닥 아래로 가라앉는다.</summary>
    public void Leave()
    {
        _tween?.Kill();
        _tween = CreateTween().SetParallel();
        _tween.TweenProperty(Darkness, "modulate:a", 0f, 2.5f);
        _tween.TweenMethod(Callable.From<float>(value => _lift = value), SunkenBy, RiseFrom, 2.5f).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        _tween.Chain().TweenCallback(Callable.From(() => Visible = false));
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        bool alive = !Health.IsDepleted;
        _time += alive ? (float)delta : 0f;
        if (alive)
            Picture.Frame = (int)(_time * FramesPerSecond * (IsEnraged ? 1.6f : 1f)) % (Picture.Hframes * Picture.Vframes);
        _flash = Mathf.MoveToward(_flash, 0f, 6f * (float)delta);
        Figure.Position = (_rest + new Vector2(Mathf.Sin(_time * 0.7f), Mathf.Sin(_time * 1.1f)) * Sway + new Vector2(0f, _lift)).Round();
        Picture.Modulate = Colors.White.Lerp(new Color(0.3f, 0.3f, 0.42f), Shade).Lerp(new Color(1.7f, 1.7f, 1.9f), _flash);
        // 앞의 주름이 배경과 이어진 그림이라 늘 같은 빛을 받는다. 어두워지는 장면에서도 사내는 조금 더 밝게 남는다.
        Core.Modulate = Picture.Modulate.Lerp(Colors.White, 0.25f * Shade);
    }

    private void SetPicture(Texture2D texture, Vector2I frames)
    {
        Picture.Frame = 0;
        Picture.Hframes = frames.X;
        Picture.Vframes = frames.Y;
        Picture.Texture = texture;
    }

    protected override void Fall()
    {
        Face.SetExposed(false);
        Core.Play(Limp);
        _tween?.Kill();
        _tween = CreateTween();
        var random = Stage.Random;
        for (int i = 0; i < 7; i++)
        {
            _tween.TweenCallback(Callable.From(() =>
            {
                var at = Face.GlobalPosition + new Vector2(random.RandfRange(-110f, 90f), random.RandfRange(-50f, 60f));
                Splash.Burst(this, Vector2.Up, 16, 120f, new Color(1f, 0.7f, 0.35f), 0f, 160f, 180f, at);
                _flash = 0.8f;
            }));
            _tween.TweenInterval(0.13f);
        }
        _tween.TweenCallback(Callable.From(() => SetPicture(BrokenTexture, Vector2I.One)));
        _tween.TweenMethod(Callable.From<float>(value => _lift = value), 0f, SunkenBy, 0.8f)
            .SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
    }
}
