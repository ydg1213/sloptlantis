using Godot;

namespace Fisola;

/// <summary>천천히 다가오며 물 덩이를 부채꼴로 여러 번 뱉는다.</summary>
public partial class SerpentSpitMove : BossMove
{
    [Export] public SerpentBody Body { get; set; }
    [Export] public int Volleys = 3;
    [Export] public int Shots = 3;
    [Export] public int EnragedShots = 5;
    [Export] public float SpreadDegrees = 20f;
    [Export] public float Speed = 115f;
    [Export] public float WarnTime = 0.8f;
    [Export] public float Interval = 0.7f;
    [Export] public Color ShotColor = new(0.55f, 0.95f, 0.6f);

    protected override bool Step(float delta)
    {
        Body.Steer(Stage.PlayerPosition, 60f, 2.6f, delta);
        float beat = Mathf.PosMod(Time - WarnTime, Interval);
        bool wasThreatening = Body.Threatening;
        Body.Threatening = Time < WarnTime + (Volleys - 1) * Interval && beat > Interval - 0.3f;
        if (Body.Threatening && !wasThreatening)
            Warn();
        Body.Pose = Body.Threatening || beat < 0.25f && Time > WarnTime ? "open" : "closed";
        for (int i = 0; i < Volleys; i++)
        {
            if (Passed(WarnTime + i * Interval))
                Spit(i);
        }
        if (Time < WarnTime + Volleys * Interval)
            return false;
        Body.Relax();
        return true;
    }

    private void Spit(int volley)
    {
        SoundStrike();
        int count = Enraged ? EnragedShots : Shots;
        var from = Body.GlobalPosition + Vector2.FromAngle(Body.Heading) * 20f;
        for (int i = 0; i < count; i++)
        {
            float offset = i - (count - 1) / 2f + volley % 2 * 0.5f;
            Stage.Shoot(from, Vector2.FromAngle(Body.Heading + Mathf.DegToRad(offset * SpreadDegrees)) * Speed, ShotColor, 5f);
        }
    }

    public override void Cancel() => Body.Relax();
}
