using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 구멍에 숨어 꿈틀거리다가 다른 구멍으로 나와 공격하는 기술. 숨어 있는 구멍 위의 바위를 떨어뜨려 막으면
/// 다른 구멍에서 어지러워하며 튀어나와 무방비가 된다.
/// </summary>
public abstract partial class VentMove : CounterableMove
{
    [Export] public VentWorm Worm { get; set; }
    [Export] public Vent[] Vents { get; set; } = System.Array.Empty<Vent>();
    /// <summary>숨어서 거품을 내는 시간. 이때 바위를 떨어뜨린다.</summary>
    [Export] public float LurkTime = 1.6f;
    [Export] public float HideSpeed = 320f;

    /// <summary>공격을 시작한 뒤 지난 시간(초).</summary>
    protected float Elapsed => Time - _attackAt;

    private float _hiddenAt;
    private float _attackAt;

    public override void _Ready()
    {
        foreach (var vent in Vents)
            vent.Plugged += OnPlugged;
    }

    protected override void Prepare()
    {
        _hiddenAt = Worm.IsOut ? -1f : 0f;
        _attackAt = -1f;
    }

    protected override bool Act(float delta)
    {
        if (_hiddenAt < 0f)
        {
            if (Worm.Withdraw(HideSpeed, delta))
                _hiddenAt = Time;
            return false;
        }
        if (_attackAt >= 0f)
            return Attack(delta);
        bool known = Worm.Home != null;
        if (known)
            Worm.Home.Stirring = 0.45f;
        if (Time < _hiddenAt + LurkTime)
            return false;
        Calm();
        _attackAt = Time;
        BeginAttack();
        return false;
    }

    /// <summary>어느 구멍에서 나올지 정하고 예고를 시작한다.</summary>
    protected abstract void BeginAttack();
    /// <summary>끝나면 true.</summary>
    protected abstract bool Attack(float delta);

    /// <summary>공격을 시작한 뒤의 그 시각을 이번 프레임에 막 지났는지.</summary>
    protected bool PassedAttack(float moment) => Passed(_attackAt + moment);

    /// <summary>막히지 않은 구멍을 플레이어에게 가까운 순서로 늘어놓는다. 모두 막혔으면 전부 돌려준다.</summary>
    protected Vent[] OpenVents()
    {
        float x = Stage.PlayerPosition.X;
        var open = Vents.Where(vent => !vent.Blocked).ToArray();
        return (open.Length > 0 ? open : Vents).OrderBy(vent => Mathf.Abs(vent.GlobalPosition.X - x)).ToArray();
    }

    /// <summary>싸움터 안으로 맞춘 자리.</summary>
    protected Vector2 Inside(Vector2 at)
    {
        var area = Stage.Arena.Grow(-22f);
        return at.Clamp(area.Position, area.End);
    }

    private void OnPlugged(Vent vent)
    {
        if (Running && _hiddenAt >= 0f && _attackAt < 0f && vent == Worm.Home)
            Break();
    }

    protected override void OnBroken()
    {
        Calm();
        var exit = Vents.Where(vent => vent != Worm.Home && !vent.Blocked).DefaultIfEmpty(Vents[0])
            .MinBy(vent => vent.GlobalPosition.DistanceTo(Stage.PlayerPosition));
        Worm.Emerge(exit);
        Worm.Relax();
        Worm.Pose = "stunned";
        Stage.Shake(5f, 0.3f);
        Splash.Burst(Worm, Vector2.Up, 30, 150f, new Color(1f, 0.85f, 0.6f), 0f, -40f, 90f, exit.Mouth);
    }

    protected override void Reel(float delta) =>
        Worm.Reach(Worm.Home.Mouth + new Vector2(Mathf.Sin(Time * 3f) * 26f, -46f), 240f, delta);

    protected override void CleanUp()
    {
        Calm();
        Worm.Relax();
    }

    private void Calm()
    {
        foreach (var vent in Vents)
            vent.Stirring = 0f;
    }
}
