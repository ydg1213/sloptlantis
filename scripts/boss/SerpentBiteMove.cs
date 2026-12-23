using Godot;

namespace Fisola;

/// <summary>입을 벌리고 플레이어를 쫓아와 연달아 문다. 크게 돌기 때문에 방향을 바꾸면 따돌릴 수 있다.</summary>
public partial class SerpentBiteMove : BossMove
{
    [Export] public SerpentBody Body { get; set; }
    [Export] public int Bites = 2;
    [Export] public int EnragedBites = 3;
    [Export] public float WarnTime = 0.45f;
    [Export] public float LungeTime = 0.75f;
    [Export] public float LungeSpeed = 215f;
    [Export] public float TurnDegrees = 75f;
    [Export] public float RestTime = 0.3f;

    protected override bool Step(float delta)
    {
        float cycle = WarnTime + LungeTime + RestTime;
        float t = Mathf.PosMod(Time, cycle);
        if (Time >= cycle * (Enraged ? EnragedBites : Bites))
        {
            Body.Relax();
            return true;
        }
        if (t < WarnTime)
        {
            if (!Body.Threatening)
                Warn();
            Body.Threatening = true;
            Body.Pose = "open";
            Body.Steer(Stage.PlayerPosition, 90f, 3.4f, delta);
        }
        else if (t < WarnTime + LungeTime)
        {
            if (!Body.Bite.Live)
                SoundStrike();
            Body.Threatening = false;
            Body.Bite.Live = true;
            Body.Steer(Stage.PlayerPosition, LungeSpeed, Mathf.DegToRad(TurnDegrees), delta);
        }
        else
        {
            Body.Bite.Live = false;
            Body.Pose = "closed";
            Body.Steer(Stage.PlayerPosition, 70f, 3f, delta);
        }
        return false;
    }

    public override void Cancel() => Body.Relax();
}
