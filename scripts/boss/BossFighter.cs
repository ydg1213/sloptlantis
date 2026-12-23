using Godot;

namespace Fisola;

/// <summary>
/// 사람 모습 보스의 몸. 기술들이 속도, 방향, 동작을 정하면 그대로 움직인다. 노드 위치가 몸의 가운데다.
/// </summary>
public partial class BossFighter : CharacterBody2D, IDamageable, IAfflictable, IShootable
{
    /// <summary>맞을 때마다 보낸다. 세기는 공격의 피해량이다.</summary>
    [Signal] public delegate void StruckEventHandler(int amount);
    /// <summary>물방울 탄에 맞을 때마다 보낸다.</summary>
    [Signal] public delegate void ShotEventHandler();

    [Export] public BossPhase Phase { get; set; }
    [Export] public AnimatedSprite2D Sprite { get; set; }
    /// <summary>몸에 닿으면 다치는 범위. 기술을 쓰는 동안에만 켠다.</summary>
    [Export] public StrikeZone Body { get; set; }
    [Export] public float Gravity = 900f;
    [Export] public float HalfHeight = 30f;
    [Export] public StringName StandAnimation = "walk";
    [Export] public StringName FloatAnimation = "hover";
    /// <summary>가만히 서 있을 때의 동작. 비워 두면 걷기 동작의 한 장면에서 멈춘다.</summary>
    [Export] public StringName IdleAnimation = "";
    /// <summary>걷는 속도가 바뀌는 빠르기(px/초²). 기술이 아니라 걸을 때만 쓴다.</summary>
    [Export] public float WalkAcceleration = 260f;
    /// <summary>돌아서는 데 걸리는 시간(초).</summary>
    [Export] public float TurnTime = 0.12f;
    /// <summary>걷기 동작에서 가만히 서 있을 때 보여 줄 장면.</summary>
    [Export] public int StandingFrame = 6;
    /// <summary>몸을 기울여 자세를 나타낼지. 자세 그림이 따로 있으면 끈다.</summary>
    [Export] public bool Leans = true;
    /// <summary>걷기 동작의 발이 미끄러지지 않는 속도(px/초). 걷는 속도에 맞춰 동작의 빠르기를 바꾼다.</summary>
    [Export] public float StrideSpeed = 60f;
    /// <summary>돌아설 때 한 번 보여 줄 동작. 비워 두면 그림을 잠깐 좁혀 돌아선 것처럼 보인다.</summary>
    [Export] public StringName TurnAnimation = "";
    /// <summary>자세를 정하지 않은 채 공중에서 땅에 내려섰을 때 한 번 보여 줄 동작.</summary>
    [Export] public StringName TouchdownAnimation = "";
    [Export] public Color WarnColor = new(2.2f, 0.8f, 0.8f);

    /// <summary>떠 있는 동안에는 떨어지지 않는다.</summary>
    public bool Floating { get; set; }
    /// <summary>곧 공격한다는 신호로 붉게 깜빡인다.</summary>
    public bool Threatening { get; set; }
    /// <summary>바라보는 쪽. 오른쪽 1, 왼쪽 -1.</summary>
    public float Facing { get; private set; } = 1f;
    /// <summary>발을 딛는 면의 기울기(라디안). 0이면 바닥, 앞으로 벽을 타면 음수다. 발이 그 면에 닿도록 그림이 함께 돈다.</summary>
    public float Footing { get; set; }
    /// <summary>앞으로 숙인 정도(라디안). 뒤로 젖히면 음수.</summary>
    public float Lean { get; set; }

    /// <summary>기술이 정한 자세. 비어 있으면 걷거나 떠 있는 모습을 알아서 고른다.</summary>
    public StringName Pose { get; set; } = "";

    /// <summary>켜 두면 움직이는 길에 잔상을 남긴다.</summary>
    public bool Trailing { get; set; }

    private const float TrailInterval = 0.035f;

    private float _trail;
    private float _shownFacing = 1f;
    private bool _wasAloft;
    private float _time;
    private float _turn = 1f;
    private Vector2 _size = Vector2.One;
    private Vector2 _feet;
    private PoseAnimator _animator;

    public override void _Ready()
    {
        CollisionLayer = PhysicsLayers.Enemy;
        CollisionMask = PhysicsLayers.World;
        _size = Sprite.Scale;
        _feet = Sprite.Position;
        _animator = new PoseAnimator(Sprite, StandAnimation, IdleAnimation);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        if (!Floating)
            Velocity += new Vector2(0f, Gravity * dt);
        MoveAndSlide();

        // 돌아서는 그림이 없으면 잠깐 좁아졌다가 반대쪽을 본다.
        _turn = TurnAnimation.IsEmpty ? Mathf.MoveToward(_turn, Facing, 2f * dt / TurnTime) : Facing;
        Sprite.FlipH = _turn < 0f;
        Sprite.Scale = new Vector2(_size.X * Mathf.Max(0.55f, Mathf.Abs(_turn)), _size.Y);
        Sprite.Rotation = Mathf.LerpAngle(Sprite.Rotation, ((Leans ? Lean : 0f) + Footing) * Facing, 1f - Mathf.Exp(-18f * dt));
        Sprite.Position = Footing == 0f ? _feet : _feet.Rotated(Footing * Facing);
        var color = Threatening && Mathf.PosMod(_time, 0.14f) < 0.07f ? WarnColor : Colors.White;
        color.A = Sprite.Modulate.A;
        Sprite.Modulate = color;
        Animate();
        LeaveTrail(dt);
    }

    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (!Phase.IsVulnerable)
            return false;
        // 세기만 보는 쪽도 있으므로 짧은 무적 중이어도 맞은 사실은 알린다.
        EmitSignal(SignalName.Struck, amount);
        return Phase.IsVulnerable && Phase.Health.TakeDamage(amount, sourcePosition);
    }

    public bool IsDefeated => Phase.Health.IsDepleted;

    public bool Afflict(int amount, Vector2 sourcePosition) => Phase.IsVulnerable && Phase.Health.TakeDamage(amount, sourcePosition);

    public void OnShot()
    {
        if (Phase.IsVulnerable)
            EmitSignal(SignalName.Shot);
    }

    public void FaceTowards(float x)
    {
        if (Mathf.Abs(x - GlobalPosition.X) > 2f)
            Facing = Mathf.Sign(x - GlobalPosition.X);
    }

    /// <summary>서서히 빨라지거나 느려지며 걷는다.</summary>
    public void Walk(float speed, float delta) =>
        Velocity = new Vector2(Mathf.MoveToward(Velocity.X, speed, WalkAcceleration * delta), Velocity.Y);

    /// <summary>그림 묶음을 통째로 바꾼다. 보여 주던 자세는 이어진다.</summary>
    public void Wear(SpriteFrames frames)
    {
        if (Sprite.SpriteFrames == frames)
            return;
        Sprite.SpriteFrames = frames;
        _animator?.Reset();
    }

    /// <summary>기술이 끝나거나 끊겼을 때 평소 자세로 돌아간다.</summary>
    public void Relax()
    {
        Floating = false;
        Threatening = false;
        Body.Live = false;
        Trailing = false;
        Lean = 0f;
        Footing = 0f;
        Pose = "";
        Velocity = new Vector2(0f, Velocity.Y);
    }

    private void Animate()
    {
        bool turned = _shownFacing != Facing;
        bool landed = _wasAloft && IsOnFloor() && !Floating;
        _shownFacing = Facing;
        _wasAloft = Floating || !IsOnFloor();
        if (!Pose.IsEmpty)
        {
            _animator.Show(Pose);
            return;
        }
        float speed = Mathf.Abs(Velocity.X);
        if (landed && !TouchdownAnimation.IsEmpty)
            _animator.ShowOnce(TouchdownAnimation, IdleAnimation);
        else if (turned && !TurnAnimation.IsEmpty && !_wasAloft)
            _animator.ShowOnce(TurnAnimation, IdleAnimation);
        else if (_wasAloft)
            _animator.Show(FloatAnimation);
        else if (speed >= 5f)
            _animator.Show(StandAnimation, Mathf.Clamp(speed / StrideSpeed, 0.35f, 3f));
        else if (!IdleAnimation.IsEmpty)
            _animator.Show(IdleAnimation);
        else
            Freeze();
    }

    private void LeaveTrail(float delta)
    {
        _trail += delta;
        if (!Trailing || _trail < TrailInterval)
            return;
        _trail = 0f;
        AfterImage.Of(Sprite);
    }

    private void Freeze()
    {
        _animator.Show(StandAnimation);
        Sprite.Pause();
        Sprite.Frame = Mathf.Min(StandingFrame, Sprite.SpriteFrames.GetFrameCount(StandAnimation) - 1);
    }
}
