using Godot;

namespace Fisola;

/// <summary>
/// 헤엄치는 보스의 몸. 늘 바라보는 쪽으로 나아가며, 속도와 도는 빠르기는 서서히 바뀐다. 노드 위치가 머리(또는 몸 가운데)다.
/// 기술들은 Steer로 몰거나 Push로 떠민다. 겉모습과 맞는 자리는 상속한 클래스가 정한다. 벽에 막히는지도 몸마다 다르다.
/// </summary>
public abstract partial class SwimmerBody : Node2D
{
    /// <summary>몸이 맞을 때마다 보낸다. 세기는 공격의 피해량이다.</summary>
    [Signal] public delegate void StruckEventHandler(int amount);

    [Export] public AnimatedSprite2D Head { get; set; }
    [Export] public StrikeZone Bite { get; set; }
    /// <summary>속도가 바뀌는 빠르기. 클수록 바로 바뀐다.</summary>
    [Export] public float Response = 7f;
    [Export] public Color WarnColor = new(2.2f, 0.8f, 0.8f);

    public Vector2 Velocity { get; private set; }
    /// <summary>머리가 향하는 각도(라디안).</summary>
    public float Heading { get; protected set; } = Mathf.Pi;
    public StringName Pose { get; set; } = "closed";
    public bool Threatening { get; set; }
    /// <summary>지금 떠밀리는 중인지. 스스로 헤엄치면 풀린다.</summary>
    protected bool Pushed { get; private set; }

    private float _speed;
    private float _spin;

    /// <summary>나타나거나 사라진다. 사라져 있으면 맞지도 움직이지도 않는다.</summary>
    public abstract void SetPresent(bool present);

    /// <summary>그 자리에 heading을 바라보게 놓는다.</summary>
    public abstract void PlaceAt(Vector2 globalPosition, float heading);

    /// <summary>맞아도 다치지 않게 막는다. 맞은 사실은 Struck으로 알린다.</summary>
    public virtual void SetGuarded(bool guarded) { }

    /// <summary>target 쪽으로 최대 turn(라디안/초)만큼 돌리며 speed로 나아간다. 거의 마주 봤으면 true.</summary>
    public bool Steer(Vector2 globalTarget, float speed, float turn, float delta) =>
        Steer((globalTarget - GlobalPosition).Angle(), speed, turn, delta);

    public bool Steer(float angle, float speed, float turn, float delta)
    {
        if (Pushed)
            _speed = Mathf.Max(0f, Velocity.Dot(Vector2.FromAngle(Heading)));
        Pushed = false;
        float blend = 1f - Mathf.Exp(-Response * delta);
        _speed = Mathf.Lerp(_speed, speed, blend);
        float wanted = Mathf.Clamp(Mathf.AngleDifference(Heading, angle) * 8f, -turn, turn);
        _spin = Mathf.Lerp(_spin, wanted, 1f - Mathf.Exp(-12f * delta));
        Heading = Mathf.Wrap(Heading + _spin * delta, -Mathf.Pi, Mathf.Pi);
        Velocity = Vector2.FromAngle(Heading) * _speed;
        return Mathf.Abs(Mathf.AngleDifference(Heading, angle)) < 0.06f;
    }

    /// <summary>바라보는 방향은 그대로 두고 몸 전체를 민다.</summary>
    public void Push(Vector2 velocity)
    {
        Velocity = velocity;
        _spin = 0f;
        Pushed = true;
    }

    /// <summary>벽이나 바닥에 닿아 더 나아가지 못하는지. 벽을 뚫고 다니는 몸은 늘 false다.</summary>
    public bool Blocked { get; protected set; }

    /// <summary>몸이 벗어나면 안 되는 범위를 알려 준다. 벽을 뚫고 다니는 몸은 무시한다.</summary>
    public virtual void Confine(Rect2 arena) { }

    /// <summary>기술이 끝나거나 끊겼을 때 평소 모습으로 돌아간다.</summary>
    public void Relax()
    {
        Threatening = false;
        Bite.Live = false;
        Pose = "closed";
        SetGuarded(false);
    }

    /// <summary>공격하기 직전에는 붉게 깜빡인다.</summary>
    protected Color Tint(float time) => Threatening && Mathf.PosMod(time, 0.14f) < 0.07f ? WarnColor : Colors.White;
}
