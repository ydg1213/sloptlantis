using Godot;

namespace Fisola;

/// <summary>
/// 움직임 상태를 보고 애니메이션을 고른다.
/// 물에 들어가는 순간 입수 동작을 한 번 재생하고, 그 뒤에는 수영 동작을 반복하며
/// 헤엄치는 방향으로 몸을 기울인다. 물 밖에서는 기울기를 풀고 대기 동작으로 돌아간다.
/// 땅 위에서 움직이면 걷기 동작을, 가만히 서 있으면 대기 동작을 재생하고,
/// 공중에서는 오르내리는 속도에 맞는 상승과 낙하 장면을 골라 보여 주고, 내려서면 착지 동작을 한 번 재생한다.
/// 공격, 피격, 쓰러짐처럼 주인이 정한 동작이 있으면 그것을 먼저 보여 준다.
/// 가만히 있을 때 가끔(무작위 간격) 특별 대기 동작이 있으면 한 번 재생한다.
/// </summary>
public partial class BodyAnimator : Node
{
    /// <summary>IMotionStatus를 구현한 노드(보통 플레이어 자신).</summary>
    [Export] public Node Body { get; set; }
    [Export] public AnimatedSprite2D Sprite { get; set; }

    [Export] public StringName IdleAnimation { get; set; } = "idle";
    [Export] public StringName WalkAnimation { get; set; } = "walk";
    /// <summary>이 가로 속도에서 걷기 동작이 원래 빠르기(1배)로 재생된다.</summary>
    [Export] public float WalkReferenceSpeed { get; set; } = 140f;
    [Export] public StringName JumpAnimation { get; set; } = "jump";
    [Export] public StringName FallAnimation { get; set; } = "fall";
    /// <summary>다 떨어지는 자세가 된 뒤에 되풀이하는 동작.</summary>
    [Export] public StringName FallLoopAnimation { get; set; } = "fall_loop";
    [Export] public StringName LandAnimation { get; set; } = "land";
    /// <summary>상승 동작의 첫 장면과 낙하 동작의 마지막 장면이 나오는 세로 속도.</summary>
    [Export] public float JumpReferenceSpeed { get; set; } = 270f;
    [Export] public float FallReferenceSpeed { get; set; } = 260f;
    /// <summary>이보다 천천히 내려서면 착지 동작을 하지 않는다.</summary>
    [Export] public float LandingMinSpeed { get; set; } = 120f;
    [Export] public StringName DiveAnimation { get; set; } = "dive";
    [Export] public StringName SwimAnimation { get; set; } = "swim";
    /// <summary>가만히 서 있을 때 가끔 끼어드는 동작. 비우면 쓰지 않는다.</summary>
    [Export] public StringName IdleVariantAnimation { get; set; } = "idle_special";
    /// <summary>특별 대기 동작 사이의 최소/최대 간격(초).</summary>
    [Export] public float IdleVariantMinDelay { get; set; } = 4f;
    [Export] public float IdleVariantMaxDelay { get; set; } = 9f;
    /// <summary>이 속도보다 느리면 가만히 서 있는 것으로 본다.</summary>
    [Export] public float StillSpeed { get; set; } = 5f;

    /// <summary>이 속도에서 수영 동작이 원래 빠르기(1배)로 재생된다.</summary>
    [Export] public float SwimReferenceSpeed { get; set; } = 120f;
    /// <summary>멈춰 떠 있을 때의 수영 동작 빠르기 배율.</summary>
    [Export] public float SwimIdleSpeedScale { get; set; } = 0.4f;
    /// <summary>헤엄칠 때 몸이 기울 수 있는 최대 각도(도).</summary>
    [Export] public float MaxTiltDegrees { get; set; } = 50f;
    /// <summary>이 속도보다 느리면 몸을 수평으로 되돌린다. 부력으로 떠오르는 정도로는 기울지 않게 한다.</summary>
    [Export] public float TiltMinSpeed { get; set; } = 60f;
    [Export] public float TiltSharpness { get; set; } = 10f;

    private IMotionStatus _status;
    private bool _wasSwimming;
    private bool _acting;
    private int _lastActionSerial;
    private bool _diving;
    private bool _idleVariantPlaying;
    private bool _landing;
    private float _fallSpeed;
    private float _idleVariantTimer;

    public override void _Ready()
    {
        _status = Body as IMotionStatus;
        if (Sprite != null)
            Sprite.AnimationFinished += OnAnimationFinished;
        ResetIdleVariantTimer();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_status == null || Sprite == null)
            return;

        float dt = (float)delta;
        bool swimming = _status.IsSwimming;

        if (UpdateAction())
        {
            _wasSwimming = swimming;
            _diving = false;
            _idleVariantPlaying = false;
            _landing = false;
            _fallSpeed = 0f;
            Sprite.Rotation = _status.ActionTilt;
            return;
        }

        if (swimming && !_wasSwimming)
            StartDive();
        else if (!swimming)
            _diving = false;
        _wasSwimming = swimming;

        if (swimming)
            _fallSpeed = 0f;
        if (!swimming)
            UpdateLand(dt);
        else if (!_diving)
            Play(SwimAnimation, SwimSpeedScale());

        Sprite.Rotation = Mathf.LerpAngle(Sprite.Rotation, TargetTilt(swimming && !_diving),
            1f - Mathf.Exp(-TiltSharpness * dt));
    }

    /// <summary>주인이 정한 동작이 있으면 재생하고 true를 돌려준다.</summary>
    private bool UpdateAction()
    {
        var action = _status.ActionAnimation;
        if (!HasAnimation(action))
        {
            _acting = false;
            return false;
        }

        if (!_acting || _lastActionSerial != _status.ActionSerial)
        {
            _acting = true;
            _lastActionSerial = _status.ActionSerial;
            Sprite.SpeedScale = 1f;
            Sprite.Play(action);
            Sprite.Frame = 0;
        }
        return true;
    }

    private void UpdateLand(float dt)
    {
        float speed = _status.Velocity.Y;
        if (!_status.IsGrounded && HasAnimation(speed < 0f ? JumpAnimation : FallAnimation))
        {
            _idleVariantPlaying = false;
            _landing = false;
            _fallSpeed = speed;
            if (speed < 0f)
                Pose(JumpAnimation, 1f + speed / JumpReferenceSpeed);
            else if (speed < FallReferenceSpeed || !HasAnimation(FallLoopAnimation))
                Pose(FallAnimation, speed / FallReferenceSpeed);
            else
                Play(FallLoopAnimation, 1f);
            return;
        }

        if (_fallSpeed > LandingMinSpeed && HasAnimation(LandAnimation))
        {
            _landing = true;
            Sprite.SpeedScale = 1f;
            Sprite.Play(LandAnimation);
        }
        _fallSpeed = 0f;
        _landing &= _status.Velocity.Length() < StillSpeed;
        if (!_landing)
            UpdateIdle(dt);
    }

    /// <summary>동작을 재생하지 않고, 진행 정도(0~1)에 맞는 한 장면만 보여 준다.</summary>
    private void Pose(StringName animation, float progress)
    {
        int last = Sprite.SpriteFrames.GetFrameCount(animation) - 1;
        Sprite.Pause();
        Sprite.Animation = animation;
        Sprite.Frame = Mathf.RoundToInt(Mathf.Clamp(progress, 0f, 1f) * last);
    }

    private void UpdateIdle(float dt)
    {
        bool still = _status.Velocity.Length() < StillSpeed;
        if (_idleVariantPlaying && still)
            return;
        _idleVariantPlaying = false;

        if (!still)
        {
            ResetIdleVariantTimer();
            if (_status.IsGrounded && HasAnimation(WalkAnimation))
            {
                float speed = Mathf.Abs(_status.Velocity.X) / WalkReferenceSpeed;
                Play(WalkAnimation, Mathf.Clamp(speed, 0.5f, 1.5f));
                return;
            }
        }
        else if ((_idleVariantTimer -= dt) <= 0f && HasAnimation(IdleVariantAnimation))
        {
            _idleVariantPlaying = true;
            ResetIdleVariantTimer();
            Sprite.SpeedScale = 1f;
            Sprite.Play(IdleVariantAnimation);
            return;
        }
        Play(IdleAnimation, 1f);
    }

    private void ResetIdleVariantTimer() =>
        _idleVariantTimer = (float)GD.RandRange(IdleVariantMinDelay, IdleVariantMaxDelay);

    private bool HasAnimation(StringName name) =>
        name != null && !name.IsEmpty && Sprite.SpriteFrames?.HasAnimation(name) == true;

    private void StartDive()
    {
        if (!HasAnimation(DiveAnimation))
            return;
        _idleVariantPlaying = false;
        _diving = true;
        Sprite.SpeedScale = 1f;
        Sprite.Play(DiveAnimation);
    }

    private void OnAnimationFinished()
    {
        if (Sprite.Animation == DiveAnimation)
            _diving = false;
        else if (Sprite.Animation == IdleVariantAnimation)
            _idleVariantPlaying = false;
        else if (Sprite.Animation == LandAnimation)
            _landing = false;
    }

    private void Play(StringName animation, float speedScale)
    {
        Sprite.SpeedScale = speedScale;
        if (Sprite.Animation != animation || !Sprite.IsPlaying())
            Sprite.Play(animation);
    }

    private float SwimSpeedScale()
    {
        float t = Mathf.Clamp(_status.Velocity.Length() / SwimReferenceSpeed, 0f, 1f);
        return Mathf.Lerp(SwimIdleSpeedScale, 1f, t);
    }

    private float TargetTilt(bool tiltAllowed)
    {
        Vector2 v = _status.Velocity;
        if (!tiltAllowed || v.Length() < TiltMinSpeed)
            return 0f;
        float max = Mathf.DegToRad(MaxTiltDegrees);
        float angle = Mathf.Clamp(Mathf.Atan2(v.Y, Mathf.Abs(v.X)), -max, max);
        // 왼쪽을 볼 때는 그림이 좌우 반전되므로 기울기 방향도 뒤집는다.
        return Sprite.FlipH ? -angle : angle;
    }
}
