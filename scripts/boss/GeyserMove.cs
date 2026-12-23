using Godot;

namespace Fisola;

/// <summary>무기로 바닥을 내리쳐 플레이어 쪽으로 물기둥을 차례로 솟게 한다. 한 기둥은 플레이어가 서 있던 곳에서 솟고, 마지막 기둥은 옮겨 간 자리를 다시 노린다. 기둥 사이로 비켜서거나 등 뒤로 넘어가 피한다.</summary>
public partial class GeyserMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public float WarnTime = 0.5f;
    [Export] public int Count = 7;
    [Export] public float Spacing = 52f;
    [Export] public float Interval = 0.13f;
    /// <summary>줄이 끝난 뒤 다시 노리는 기둥까지의 시간.</summary>
    [Export] public float ChaseTime = 0.3f;
    [Export] public float Recovery = 1f;

    [Export] public StringName WarnPose = "";
    [Export] public StringName StrikePose = "";

    private float _first;
    private float _way;

    protected override void OnBegin()
    {
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Threatening = true;
        Fighter.Lean = -0.3f;
        Fighter.Pose = WarnPose;
        Warn();
    }

    protected override bool Step(float delta)
    {
        if (Passed(WarnTime))
        {
            Fighter.Threatening = false;
            Fighter.Lean = 0.45f;
            Fighter.Pose = StrikePose;
            Aim();
        }
        for (int i = 0; i < Count; i++)
        {
            if (Passed(WarnTime + i * Interval))
                Erupt(_first + _way * Spacing * i);
        }
        float end = WarnTime + Count * Interval + ChaseTime;
        if (Passed(end))
            Erupt(Stage.PlayerPosition.X);
        if (Time < end + Recovery)
            return false;
        Fighter.Relax();
        return true;
    }

    /// <summary>보스 앞에서 시작해 플레이어가 서 있는 곳을 꼭 지나도록 줄을 맞춘다.</summary>
    private void Aim()
    {
        float from = Fighter.GlobalPosition.X;
        float target = Stage.PlayerPosition.X;
        _way = target >= from ? 1f : -1f;
        _first = target - _way * Spacing * Mathf.Floor(Mathf.Abs(target - from) / Spacing);
    }

    private void Erupt(float x)
    {
        if (x > Stage.Arena.Position.X && x < Stage.Arena.End.X)
            Stage.Place(new Geyser { Erupted = SoundStrike }, new Vector2(x, Stage.Floor));
    }

    public override void Cancel() => Fighter.Relax();
}
