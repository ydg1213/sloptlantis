using Godot;

namespace Fisola;

/// <summary>
/// 멀리 물러나 기를 모은 뒤 플레이어에게 곧장 돌진한다. 옆으로 비키거나, 차징 공격으로 받아친다.
/// 받아치면 남은 돌진까지 모두 깨지고, 늘어진 동안 때릴 수 있으며, 부딪힌 자리에 일회용 숨구멍이 생긴다.
/// </summary>
public partial class SerpentChargeMove : BossMove
{
    private enum Part { Retreat, Turn, Aim, Dash, Pass, Broken }

    [Export] public SwimmerBody Body { get; set; }
    [Export] public float RetreatSpeed = 230f;
    [Export] public float RetreatTime = 1.6f;
    [Export] public float AimTime = 1.1f;
    /// <summary>겨눈 방향이 굳은 뒤 튀어 나가기까지의 시간.</summary>
    [Export] public float LockTime = 0.35f;
    [Export] public float DashSpeed = 400f;
    [Export] public float Recovery = 0.7f;
    [Export] public int Dashes = 1;
    [Export] public int EnragedDashes = 2;
    /// <summary>기를 모으며 겨누는 동안 나는 소리. WarnSound는 방향이 굳는 순간에 난다.</summary>
    [Export] public SoundEffect AimSound { get; set; }
    /// <summary>받아쳤을 때 나는 소리.</summary>
    [Export] public SoundEffect BrokenSound { get; set; }

    [ExportGroup("받아치기")]
    /// <summary>이보다 센 공격이어야 받아친다. 차징 공격의 피해량이다.</summary>
    [Export] public int CounterDamage = 3;
    [Export] public float BrokenTime = 3.2f;
    [Export] public float KnockBack = 170f;
    /// <summary>숨구멍이 플레이어에게서 떨어져 생기는 거리. 원할 때 쓰도록 바로 닿지 않게 한다.</summary>
    [Export] public float AirDistance = 64f;
    /// <summary>받아쳤을 때 숨구멍이 생기는지.</summary>
    [Export] public bool LeavesAir = true;
    /// <summary>true면 받아쳤을 때 튕겨 나가지 않고 바닥으로 비껴가 꽂힌다.</summary>
    [Export] public bool SticksInFloor;
    [Export] public Color FloorChips = new(0.75f, 0.92f, 1f);

    private Part _part;
    private float _since;
    private int _left;
    private Vector2 _corner;
    private Vector2 _aim;
    private AimLine _line;
    private SingleBreathHole _air;
    private bool _plunged;

    private float Elapsed => Time - _since;

    public override void _Ready() => Body.Struck += OnStruck;

    protected override void OnBegin()
    {
        _left = Enraged ? EnragedDashes : Dashes;
        Retreat();
    }

    protected override bool Step(float delta)
    {
        switch (_part)
        {
            case Part.Retreat:
                Body.Steer(_corner, RetreatSpeed, 5.5f, delta);
                if (Body.GlobalPosition.DistanceTo(_corner) < 26f || Elapsed > RetreatTime)
                    EnterPart(Part.Turn);
                break;
            case Part.Turn:
                // 벽 앞에서 크게 돌아 플레이어를 마주 본다.
                if (Body.Steer(Stage.PlayerPosition, 170f, 4.2f, delta) || Elapsed > 1.7f)
                    Aim();
                break;
            case Part.Aim:
                bool locked = Elapsed > AimTime;
                if (!locked)
                {
                    Body.Steer(Stage.PlayerPosition, 14f, 1.6f, delta);
                    _aim = Vector2.FromAngle(Body.Heading);
                }
                else
                {
                    // 튀어 나가기 직전에 몸을 뒤로 당긴다.
                    Body.Push(-_aim * 30f);
                    if (!Body.Threatening)
                        Warn();
                }
                Body.Threatening = locked;
                _line.Aim(Body.GlobalPosition, _aim, Elapsed / AimTime, locked);
                if (Elapsed > AimTime + LockTime)
                    Dash();
                break;
            case Part.Dash:
                // 긴 몸이 벽에 박히지 않게 옆벽에서는 일찍 돌고, 위아래는 끝까지 쫓는다.
                Body.Steer(_aim.Angle(), DashSpeed, 20f, delta);
                if (Body.Blocked && Elapsed > 0.1f)
                {
                    Crash();
                    break;
                }
                if (!Stage.Arena.GrowIndividual(-70f, -18f, -70f, -18f).HasPoint(Body.GlobalPosition) && _aim.Dot(Stage.Arena.GetCenter() - Body.GlobalPosition) < 0f)
                    EnterPart(Part.Pass);
                break;
            case Part.Pass:
                Body.Bite.Live = false;
                Body.Threatening = false;
                Body.Pose = "closed";
                Body.Steer(Stage.Arena.GetCenter(), 120f, 4.5f, delta);
                if (Elapsed < Recovery)
                    break;
                if (_left <= 0)
                    return true;
                Retreat();
                break;
            case Part.Broken:
                if (SticksInFloor)
                    Plunge();
                else
                    Body.Push(Body.Velocity.MoveToward(new Vector2(0f, 8f), 260f * delta));
                if (Elapsed < BrokenTime)
                    break;
                Body.Relax();
                return true;
        }
        return false;
    }

    public override void Cancel()
    {
        RemoveLine();
        Body.Relax();
        _part = Part.Pass;
    }

    private void EnterPart(Part part)
    {
        _part = part;
        _since = Time;
    }

    /// <summary>플레이어에게서 먼 쪽 벽 앞으로 물러난다.</summary>
    private void Retreat()
    {
        _left--;
        var player = Stage.PlayerPosition;
        bool goRight = player.X < Stage.Arena.GetCenter().X;
        _corner = new Vector2(goRight ? Stage.Arena.End.X - 46f : Stage.Arena.Position.X + 46f,
            Mathf.Clamp(player.Y, Stage.Arena.Position.Y + 50f, Stage.Arena.End.Y - 50f));
        EnterPart(Part.Retreat);
    }

    private void Aim()
    {
        EnterPart(Part.Aim);
        Body.Pose = "charge";
        Stage.Sound(AimSound);
        _line = Stage.Place(new AimLine(), Body.GlobalPosition);
    }

    private void Dash()
    {
        EnterPart(Part.Dash);
        SoundStrike();
        RemoveLine();
        Body.Pose = "open";
        Body.Bite.Live = true;
    }

    /// <summary>벽에 부딪혀 멈춘다.</summary>
    private void Crash()
    {
        Stage.Shake(4f, 0.25f);
        Splash.Burst(Body, -_aim, 18, 130f, FloorChips, 0f, 60f, 90f, Body.GlobalPosition + _aim * 34f);
        EnterPart(Part.Pass);
    }

    private void OnStruck(int amount)
    {
        bool rushing = _part == Part.Dash || _part == Part.Aim && Elapsed > AimTime;
        if (Stage == null || !rushing || amount < CounterDamage)
            return;
        var clash = Body.GlobalPosition + _aim * 14f;
        RemoveLine();
        Body.Relax();
        Body.Pose = "stunned";
        Body.Push(-_aim * KnockBack);
        EnterPart(Part.Broken);
        Stage.Sound(BrokenSound);
        Splash.Burst(Body, -_aim, 36, 190f, Colors.White, 0f, 0f, 70f, clash);
        if (LeavesAir)
            OpenAir(clash - _aim * AirDistance);
        _plunged = false;
    }

    /// <summary>비껴간 힘 그대로 바닥에 가서 박힌다.</summary>
    private void Plunge()
    {
        if (_plunged)
            return;
        float side = Mathf.Sign(_aim.X) == 0f ? 1f : Mathf.Sign(_aim.X);
        var way = new Vector2(side * 0.75f, 1f).Normalized();
        Body.Steer(way.Angle(), 300f, 16f, 1f / 60f);
        if (Body.GlobalPosition.Y < Stage.Floor - 40f && Elapsed < 1.2f)
            return;
        _plunged = true;
        Body.Push(Vector2.Zero);
        Stage.Shake(6f, 0.35f);
        Splash.Burst(Body, Vector2.Up, 30, 170f, FloorChips, 0f, 120f, 80f, new Vector2(Body.GlobalPosition.X + side * 30f, Stage.Floor - 4f));
    }

    private void OpenAir(Vector2 at)
    {
        if (IsInstanceValid(_air))
            _air.QueueFree();
        var inside = Stage.Arena.Grow(-34f);
        _air = Stage.Place(new SingleBreathHole(), at.Clamp(inside.Position, inside.End));
    }

    private void RemoveLine()
    {
        if (IsInstanceValid(_line))
            _line.QueueFree();
        _line = null;
    }
}
