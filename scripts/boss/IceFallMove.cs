using Godot;

namespace Fisola;

/// <summary>천장의 얼음을 들이받아 고드름을 떨어뜨린다. 하나는 플레이어 위에, 나머지는 사이를 두고 떨어진다.</summary>
public partial class IceFallMove : BossMove
{
    [Export] public SwimmerBody Body { get; set; }
    [Export] public Texture2D IceArt { get; set; }
    [Export] public float IceScale = 0.4f;
    [Export] public float RiseSpeed = 260f;
    [Export] public float RiseTime = 1.6f;
    /// <summary>고드름이 떨리기 시작한 뒤 떨어지기까지의 시간.</summary>
    [Export] public float WarnTime = 0.6f;
    [Export] public int Rams = 2;
    [Export] public int EnragedRams = 3;
    [Export] public float Spacing = 74f;
    [Export] public float Recovery = 1f;

    private float _ramAt;
    private int _left;
    private bool _backing;

    protected override void OnBegin()
    {
        _left = Enraged ? EnragedRams : Rams;
        _ramAt = -1f;
        _backing = false;
        Body.Pose = "charge";
    }

    protected override bool Step(float delta)
    {
        if (_left <= 0)
        {
            Body.Pose = "closed";
            Body.Steer(Stage.Arena.GetCenter() + new Vector2(0f, 20f), 70f, 2.6f, delta);
            return Time > _ramAt + Recovery;
        }
        float x = Mathf.Lerp(Stage.PlayerPosition.X, Stage.Arena.GetCenter().X, 0.4f);
        var top = new Vector2(Stage.ClampX(x, 60f), Stage.Arena.Position.Y);
        if (_backing)
        {
            // 한 번 물러났다가 다시 들이받는다.
            Body.Push(new Vector2(0f, 60f));
            _backing = Time < _ramAt + 0.75f;
            return false;
        }
        Body.Steer(top, RiseSpeed, 9f, delta);
        if (Body.GlobalPosition.Y > top.Y + 46f && Time < _ramAt + RiseTime + 1f)
            return false;
        Ram();
        return false;
    }

    private void Ram()
    {
        _left--;
        _ramAt = Time;
        _backing = true;
        Stage.Shake(6f, 0.4f);
        Warn();
        Splash.Burst(Body, Vector2.Down, 20, 120f, new Color(0.8f, 0.95f, 1f), 0f, 90f, 80f, new Vector2(Body.GlobalPosition.X, Stage.Arena.Position.Y + 4f));
        float player = Stage.PlayerPosition.X;
        int reach = Mathf.CeilToInt(Stage.Arena.Size.X / Spacing);
        for (int i = -reach; i <= reach; i++)
        {
            float x = player + i * Spacing + (i == 0 ? 0f : Stage.Random.RandfRange(-8f, 8f));
            if (x < Stage.Arena.Position.X + 14f || x > Stage.Arena.End.X - 14f)
                continue;
            Stage.Place(new FallingIce { Art = IceArt, ArtScale = IceScale, Delay = WarnTime, Floor = Stage.Floor, Fell = i == 0 ? SoundStrike : null },
                new Vector2(x, Stage.Arena.Position.Y));
        }
    }

    public override void Cancel() => Body.Relax();
}
