using Godot;

namespace Fisola;

/// <summary>제자리에서 여러 차례 나눠 쏘는 기술. 무엇을 어떻게 쏠지는 상속한 클래스가 정한다.</summary>
public abstract partial class VolleyMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public float WarnTime = 0.7f;
    [Export] public int Salvos = 2;
    [Export] public int EnragedSalvos = 3;
    [Export] public float Interval = 0.8f;
    /// <summary>두 번째부터 쏘기 전에 붉게 깜빡이는 시간.</summary>
    [Export] public float NextWarnTime = 0.45f;
    [Export] public float Recovery = 0.7f;
    /// <summary>탄이 나가는 자리. X는 앞쪽이다.</summary>
    [Export] public Vector2 Muzzle = new(20f, -20f);
    [Export] public StringName WarnPose = "";
    [Export] public StringName FirePose = "";

    protected Vector2 MuzzlePosition => Fighter.GlobalPosition + new Vector2(Muzzle.X * Fighter.Facing, Muzzle.Y);

    protected override void OnBegin()
    {
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        WindUp();
    }

    protected override bool Step(float delta)
    {
        int salvos = Enraged ? EnragedSalvos : Salvos;
        for (int i = 0; i < salvos; i++)
        {
            float at = WarnTime + i * Interval;
            if (i > 0 && Passed(at - NextWarnTime))
                WindUp();
            if (!Passed(at))
                continue;
            Fighter.Threatening = false;
            Fighter.Pose = FirePose;
            SoundStrike();
            Fire(i);
        }
        if (Time < WarnTime + (salvos - 1) * Interval + Recovery)
            return false;
        Fighter.Relax();
        return true;
    }

    /// <summary>salvo번째(0부터)로 쏜다.</summary>
    protected abstract void Fire(int salvo);

    private void WindUp()
    {
        Fighter.Threatening = true;
        Fighter.Pose = WarnPose;
        Warn();
    }

    public override void Cancel() => Fighter.Relax();
}
