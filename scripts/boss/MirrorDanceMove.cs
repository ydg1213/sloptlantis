using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 눈보라 속에서 여럿으로 나뉘어 춤추다가 차례로 돌며 덮친다. 눈보라는 기술이 끝날 때까지 치고, 진짜에게만 그림자가 있다.
/// 그 사이에 진짜를 때리면 부채가 부서지며 무방비가 된다.
/// </summary>
public partial class MirrorDanceMove : CounterableMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public int Clones = 2;
    [Export] public int EnragedClones = 3;
    /// <summary>몸이 눈 속으로 사라지는 시간, 다시 나타나 인사하는 시간, 멈춰 서서 바라보는 시간.</summary>
    [Export] public float VanishTime = 0.6f;
    [Export] public float BowTime = 0.9f;
    [Export] public float StareTime = 1.4f;
    [Export] public float WarnTime = 0.6f;
    [Export] public float SpinTime = 0.7f;
    [Export] public float SpinSpeed = 330f;
    [Export] public float Recovery = 1f;
    [Export] public Vector2 SpinSize = new(52f, 40f);
    [Export] public StringName VanishPose = "raise";
    [Export] public StringName BowPose = "bow";
    [Export] public StringName StarePose = "stand";
    [Export] public StringName WarnPose = "raise";
    [Export] public StringName SpinPose = "spin";
    [Export] public StringName BrokenPose = "stunned";

    private readonly List<DancerClone> _clones = new();
    private SnowVeil _snow;
    private Shade _shade;
    private int _turn;
    private int _count;
    /// <summary>진짜가 덮치는 차례.</summary>
    private int _real;

    private float Appear => VanishTime;
    private float Stare => Appear + BowTime;
    private float Attacks => Stare + StareTime;
    private float Beat => WarnTime + SpinTime;

    public override void _Ready() => Fighter.Struck += OnStruck;

    protected override void Prepare()
    {
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Pose = VanishPose;
        _snow = Stage.Place(new SnowVeil { Area = Stage.Arena.Size }, Stage.Arena.Position);
    }

    protected override bool Act(float delta)
    {
        if (Time < Appear)
        {
            FadeFighter(1f - Time / VanishTime);
            return false;
        }
        if (Passed(Appear))
            Split();
        if (Time < Appear + 0.3f)
            FadeFighter((Time - Appear) / 0.3f);
        else if (Passed(Appear + 0.3f))
            FadeFighter(1f);
        if (Passed(Stare))
            StandStill();
        if (Time < Attacks)
            return false;

        for (int i = 0; i < _count; i++)
        {
            float at = Attacks + i * Beat;
            if (Passed(at))
                WindUp(i);
            if (Passed(at + WarnTime))
                Spin(i);
            if (i == _turn && Time > at + WarnTime && Time < at + Beat)
                Glide(delta);
            if (Passed(at + Beat))
                Settle(i);
        }
        return Time > Attacks + _count * Beat + Recovery;
    }

    /// <summary>싸움터에 고르게 늘어서되, 플레이어와 겹치지 않게 선다. 어느 자리가 진짜인지는 섞는다.</summary>
    private void Split()
    {
        int clones = Enraged ? EnragedClones : Clones;
        _count = clones + 1;
        float player = Stage.PlayerPosition.X;
        float gap = Stage.Arena.Size.X / _count;
        var places = Enumerable.Range(0, _count).Select(i => Stage.Arena.Position.X + gap * (i + 0.5f))
            .Select(x => Mathf.Abs(x - player) < 46f ? Stage.ClampX(player + (x < player ? -46f : 46f), 30f) : x)
            .OrderBy(_ => Stage.Random.Randf()).ToArray();
        // 진짜가 덮치는 차례도 섞는다.
        _turn = -1;
        _real = Stage.Random.RandiRange(0, _count - 1);
        Stand(Fighter, places[0]);
        Fighter.FaceTowards(player);
        Fighter.Pose = BowPose;
        _shade = new Shade { Caster = Fighter.Sprite, Position = new Vector2(0f, Fighter.HalfHeight) };
        Fighter.AddChild(_shade);
        for (int i = 1; i < _count; i++)
        {
            var clone = Stage.Place(new DancerClone { Frames = Fighter.Sprite.SpriteFrames, Look = Fighter.Sprite, StrikeSize = SpinSize }, new Vector2(places[i], Fighter.GlobalPosition.Y));
            clone.Face(player);
            clone.Pose = BowPose;
            _clones.Add(clone);
        }
    }

    private static void Stand(BossFighter fighter, float x)
    {
        fighter.GlobalPosition = new Vector2(x, fighter.GlobalPosition.Y);
        fighter.ResetPhysicsInterpolation();
    }

    /// <summary>모두 멈춰 서서 바라본다.</summary>
    private void StandStill()
    {
        Fighter.Pose = StarePose;
        foreach (var clone in Alive())
            clone.Pose = StarePose;
    }

    private DancerClone CloneAt(int turn)
    {
        int index = turn < _real ? turn : turn - 1;
        return turn != _real && index < _clones.Count && IsInstanceValid(_clones[index]) ? _clones[index] : null;
    }

    private void WindUp(int turn)
    {
        _turn = turn;
        float player = Stage.PlayerPosition.X;
        if (turn == _real)
        {
            Fighter.FaceTowards(player);
            Fighter.Threatening = true;
            Fighter.Pose = WarnPose;
            Warn();
        }
        else if (CloneAt(turn) is { } clone)
        {
            clone.Face(player);
            clone.Threatening = true;
            clone.Pose = WarnPose;
            Warn();
        }
    }

    private void Spin(int turn)
    {
        if (turn == _real)
        {
            Fighter.Threatening = false;
            Fighter.Pose = SpinPose;
            Fighter.Trailing = true;
            Fighter.Body.Live = true;
            SoundStrike();
        }
        else if (CloneAt(turn) is { } clone)
        {
            clone.Threatening = false;
            clone.Pose = SpinPose;
            clone.Live = true;
            SoundStrike();
        }
    }

    private void Glide(float delta)
    {
        if (_turn == _real)
        {
            float next = Fighter.GlobalPosition.X + Fighter.Facing * SpinSpeed * delta;
            Fighter.Velocity = new Vector2(Mathf.IsEqualApprox(Stage.ClampX(next, 28f), next) ? Fighter.Facing * SpinSpeed : 0f, Fighter.Velocity.Y);
        }
        else if (CloneAt(_turn) is { } clone)
            clone.GlobalPosition = new Vector2(Stage.ClampX(clone.GlobalPosition.X + clone.Facing * SpinSpeed * delta, 28f), clone.GlobalPosition.Y);
    }

    private void Settle(int turn)
    {
        if (turn == _real)
            Fighter.Relax();
        else
            CloneAt(turn)?.Shatter();
    }

    private void OnStruck(int amount)
    {
        if (Running && Time >= Appear && amount > 0)
            Break();
    }

    protected override void OnBroken()
    {
        Dismiss();
        Fighter.Relax();
        Fighter.Pose = BrokenPose;
        Stage.Shake(5f, 0.3f);
        Splash.Burst(Fighter, Vector2.Up, 40, 190f, new Color(0.75f, 0.92f, 1f), 0f, 200f, 180f, Fighter.GlobalPosition + new Vector2(Fighter.Facing * 18f, -6f));
    }

    protected override void CleanUp()
    {
        Dismiss();
        FadeFighter(1f);
        Fighter.Relax();
    }

    /// <summary>분신과 눈보라를 치운다.</summary>
    private void Dismiss()
    {
        foreach (var clone in Alive())
            clone.Shatter();
        _clones.Clear();
        RemoveShade();
        if (IsInstanceValid(_snow))
            _snow.Stop();
        _snow = null;
    }

    private IEnumerable<DancerClone> Alive() => _clones.Where(IsInstanceValid).ToArray();

    private void RemoveShade()
    {
        if (IsInstanceValid(_shade))
            _shade.QueueFree();
        _shade = null;
    }

    private void FadeFighter(float alpha) => Fighter.Sprite.Modulate = new Color(Fighter.Sprite.Modulate, Mathf.Clamp(alpha, 0f, 1f));
}
