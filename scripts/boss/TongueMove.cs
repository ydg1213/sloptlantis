using Godot;

namespace Fisola;

/// <summary>볼을 부풀렸다가 긴 혀를 채찍처럼 뻗는다. 겨눈 방향이 굳은 뒤에 뻗으므로 그때 뛰어넘는다.</summary>
public partial class TongueMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public Texture2D Art { get; set; }
    [Export] public float WarnTime = 0.7f;
    [Export] public float NextWarnTime = 0.6f;
    [Export] public int Whips = 1;
    [Export] public int EnragedWhips = 2;
    [Export] public float Reach = 190f;
    [Export] public float OutTime = 0.12f;
    [Export] public float HoldTime = 0.1f;
    [Export] public float BackTime = 0.2f;
    [Export] public float Recovery = 0.7f;
    /// <summary>너무 붙었을 때 물러나는 속도.</summary>
    [Export] public float BackSpeed = 130f;
    /// <summary>위아래로 겨눌 수 있는 각도.</summary>
    [Export] public float MaxDegrees = 28f;
    /// <summary>입의 자리. X는 앞쪽이다.</summary>
    [Export] public Vector2 Mouth = new(44f, -4f);
    [Export] public StringName WarnPose = "puff";
    [Export] public StringName WhipPose = "gape";

    private Tongue _tongue;
    private Vector2 _target;
    private float _strikeAt;
    private int _left;

    private float Whole => OutTime + HoldTime + BackTime;

    protected override void OnBegin()
    {
        _left = Enraged ? EnragedWhips : Whips;
        Puff(WarnTime);
    }

    protected override bool Step(float delta)
    {
        if (Time < _strikeAt)
        {
            // 입보다 안쪽에 붙어 있으면 뒷걸음질해 혀가 닿을 거리를 만든다.
            bool close = Mathf.Abs(Stage.PlayerPosition.X - Fighter.GlobalPosition.X) < Mouth.X + 24f;
            Fighter.Velocity = new Vector2(close ? -Fighter.Facing * BackSpeed : 0f, Fighter.Velocity.Y);
        }
        if (Passed(_strikeAt))
            Whip();
        if (_left > 0)
        {
            if (Time > _strikeAt + Whole)
                Puff(NextWarnTime);
            return false;
        }
        if (Time < _strikeAt + Whole + Recovery)
            return false;
        Fighter.Relax();
        return true;
    }

    private void Puff(float warning)
    {
        _left--;
        _strikeAt = Time + warning;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Threatening = true;
        Fighter.Pose = WarnPose;
        // 예고할 때 플레이어가 있던 자리로 뻗는다.
        _target = Stage.PlayerPosition;
        Warn();
    }

    private void Whip()
    {
        Fighter.Threatening = false;
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Pose = WhipPose;
        SoundStrike();
        var from = Fighter.GlobalPosition + new Vector2(Mouth.X * Fighter.Facing, Mouth.Y);
        var way = _target - from;
        float limit = Mathf.DegToRad(MaxDegrees);
        float tilt = Mathf.Clamp(Mathf.Atan2(way.Y, Mathf.Max(1f, way.X * Fighter.Facing)), -limit, limit);
        // 아래로 뻗은 혀는 바닥에서 멈춘다.
        float reach = tilt > 0.01f ? Mathf.Min(Reach, (Stage.Floor - from.Y) / Mathf.Sin(tilt)) : Reach;
        _tongue = Stage.Place(new Tongue
        {
            Art = Art, Reach = reach, OutTime = OutTime, HoldTime = HoldTime, BackTime = BackTime,
            Rotation = Fighter.Facing > 0f ? tilt : Mathf.Pi - tilt,
        }, from);
    }

    public override void Cancel()
    {
        if (IsInstanceValid(_tongue))
            _tongue.QueueFree();
        Fighter.Relax();
    }
}
