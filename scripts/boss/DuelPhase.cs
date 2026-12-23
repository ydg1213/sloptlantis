using Godot;

namespace Fisola;

/// <summary>사람 모습으로 직접 싸우는 페이즈. 쉬는 동안에는 플레이어 쪽으로 천천히 걸어온다.</summary>
public partial class DuelPhase : BossPhase, IFarewell
{
    [Export] public BossFighter Fighter { get; set; }
    /// <summary>싸우는 동안 몸을 감싸는 불길. 없어도 된다.</summary>
    [Export] public SoulFlame Flame { get; set; }
    /// <summary>싸움터 가운데에서 본 처음 자리.</summary>
    [Export] public float StartX = 90f;
    [Export] public float WalkSpeed = 45f;
    /// <summary>이보다 가까우면 더 다가가지 않는다.</summary>
    [Export] public float KeepDistance = 70f;
    /// <summary>쓰러진 뒤에도 떠나라고 할 때까지 남아 있는지.</summary>
    [Export] public bool StaysAfterFall;
    [Export] public float FallenLean = 0.5f;

    public override void Appear()
    {
        if (Visible)
            return;
        Fighter.Position = new Vector2(StartX, -Fighter.HalfHeight);
        Fighter.ResetPhysicsInterpolation();
        SetPresent(true);
        Fighter.Sprite.Modulate = Colors.Transparent;
        FadeTo(1f, 0.5f);
        Fighter.FaceTowards(Stage.Arena.GetCenter().X);
    }

    /// <summary>연출이 끝난 자리에 곧바로 나타난다.</summary>
    public void EnterAt(float x)
    {
        Fighter.GlobalPosition = new Vector2(x, Stage.Floor - Fighter.HalfHeight);
        Fighter.ResetPhysicsInterpolation();
        SetPresent(true);
        Fighter.Sprite.Modulate = Colors.White;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
    }

    /// <summary>연출이 이어받도록 곧바로 사라진다.</summary>
    public void Vanish() => SetPresent(false);

    public override void Restart()
    {
        base.Restart();
        Fighter.Velocity = Vector2.Zero;
        Fighter.Relax();
        SetPresent(false);
        if (Flame != null)
            Flame.Burning = false;
    }

    /// <summary>천천히 사라진다.</summary>
    public void Leave()
    {
        if (Visible)
            FadeTo(0f, 1.2f).TweenCallback(Callable.From(() => SetPresent(false)));
    }

    /// <summary>쓰러진 자세. 비워 두면 몸을 기울이기만 한다.</summary>
    [Export] public StringName FallenPose = "";

    protected override void Idle(float delta)
    {
        float gap = Stage.PlayerPosition.X - Fighter.GlobalPosition.X;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Walk(Mathf.Abs(gap) > KeepDistance ? Mathf.Sign(gap) * WalkSpeed : 0f, delta);
    }

    protected override void Fall()
    {
        Fighter.Relax();
        Fighter.Lean = FallenLean;
        Fighter.Pose = FallenPose;
        if (Flame != null)
            Flame.Burning = false;
        Splash.Burst(Fighter, Vector2.Up, 30, 110f, new Color(0.6f, 0.85f, 1f), 0f, 200f, 90f);
        if (!StaysAfterFall)
            Leave();
    }

    private Tween FadeTo(float alpha, float time)
    {
        _fade?.Kill();
        _fade = CreateTween();
        _fade.TweenProperty(Fighter.Sprite, "modulate:a", alpha, time);
        return _fade;
    }

    private void SetPresent(bool present)
    {
        if (!present)
            _fade?.Kill();
        Visible = present;
        Fighter.SetDeferred(Node.PropertyName.ProcessMode, (int)(present ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled));
    }

    private Tween _fade;
}
