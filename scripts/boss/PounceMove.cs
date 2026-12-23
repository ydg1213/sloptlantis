using Godot;

namespace Fisola;

/// <summary>몸을 웅크렸다가 플레이어가 있던 자리로 뛰어올라 덮치고, 내려앉으며 양쪽으로 물결을 보낸다. 물속에서도 쓴다.</summary>
public partial class PounceMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public float WarnTime = 0.58f;
    /// <summary>뛰어올라 노린 자리에 닿기까지의 시간.</summary>
    [Export] public float ReachTime = 0.42f;
    /// <summary>노릴 수 있는 가장 높은 곳(바닥에서).</summary>
    [Export] public float MaxHeight = 130f;
    [Export] public int Jumps = 1;
    [Export] public int EnragedJumps = 2;
    [Export] public float WaveSpeed = 170f;
    /// <summary>물결의 재질. GroundWave.Theme을 본다.</summary>
    [Export] public StringName WaveTheme = "wave_water";
    [Export] public Color WaveColor = new(0.45f, 0.8f, 1f);
    [Export] public float Recovery = 0.8f;
    [Export] public float Impact = 5f;
    [Export] public StringName WarnPose = "";
    [Export] public StringName AirPose = "";
    [Export] public StringName LandPose = "";

    private int _left;
    private float _jumpAt;
    private float _landed;
    private float _across;

    protected override void OnBegin()
    {
        _left = Enraged ? EnragedJumps : Jumps;
        Crouch();
    }

    protected override bool Step(float delta)
    {
        if (_landed >= 0f)
        {
            if (_left > 0 && Time > _landed + Recovery * 0.4f)
            {
                Crouch();
                return false;
            }
            if (Time < _landed + Recovery)
                return false;
            Fighter.Relax();
            return true;
        }
        if (Time < _jumpAt)
            Fighter.FaceTowards(Stage.PlayerPosition.X);
        if (Passed(_jumpAt))
            Jump();
        else if (Time > _jumpAt)
            // 튀어나온 턱에 걸려도 계속 앞으로 간다.
            Fighter.Velocity = new Vector2(_across, Fighter.Velocity.Y);
        if (Time > _jumpAt + 0.1f && Fighter.IsOnFloor())
            Land();
        return false;
    }

    private void Crouch()
    {
        _left--;
        _landed = -1f;
        _jumpAt = Time + WarnTime;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Threatening = true;
        Fighter.Pose = WarnPose;
        Warn();
    }

    private void Jump()
    {
        var player = Stage.PlayerPosition;
        var target = new Vector2(Stage.ClampX(player.X, 36f), Mathf.Clamp(player.Y, Stage.Floor - MaxHeight, Stage.Floor - Fighter.HalfHeight));
        var way = target - Fighter.GlobalPosition;
        Fighter.Threatening = false;
        Fighter.Body.Live = true;
        Fighter.Pose = AirPose;
        // 노린 자리를 지나는 포물선을 그린다.
        _across = way.X / ReachTime;
        Fighter.Velocity = new Vector2(_across, way.Y / ReachTime - Fighter.Gravity * ReachTime / 2f);
        SoundStrike();
        Stage.Dust(Fighter.GlobalPosition.X, 0f, 12, 110f);
    }

    private void Land()
    {
        _landed = Time;
        Fighter.Relax();
        Fighter.Pose = LandPose;
        Stage.Shake(Impact, 0.35f);
        foreach (float side in new[] { -1f, 1f })
            Stage.Place(new GroundWave { Speed = WaveSpeed * side, Theme = WaveTheme }, new Vector2(Fighter.GlobalPosition.X + side * 30f, Stage.Floor));
        Splash.Burst(Fighter, Vector2.Up, 24, 130f, WaveColor.Lightened(0.3f), Fighter.HalfHeight, 200f, 80f);
    }

    public override void Cancel() => Fighter.Relax();
}
