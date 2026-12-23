using Godot;

namespace Fisola;

/// <summary>가까운 구멍에서 머리를 내밀고 겨눈 뒤, 스프링처럼 튀어 올라 문다. 물고 나서 잠깐 늘어진 틈이 있다.</summary>
public partial class VentBurstMove : VentMove
{
    [Export] public float PeekTime = 0.5f;
    [Export] public float LockTime = 0.6f;
    [Export] public float Speed = 620f;
    [Export] public float Range = 210f;
    [Export] public float HoldTime = 1f;
    [Export] public int Bursts = 1;
    [Export] public int EnragedBursts = 2;

    private AimLine _line;
    private Vector2 _target;
    private float _start;
    private int _left;

    protected override void BeginAttack()
    {
        _left = Enraged ? EnragedBursts : Bursts;
        Peek();
    }

    protected override bool Attack(float delta)
    {
        float t = Elapsed - _start;
        float strike = PeekTime + LockTime;
        if (t < strike)
        {
            bool locked = t >= PeekTime;
            var mouth = Worm.Home.Mouth;
            Worm.Reach(mouth + new Vector2(0f, locked ? -8f : -20f), 110f, delta);
            if (!locked)
                _target = Inside(mouth + (Stage.PlayerPosition - mouth).LimitLength(Range));
            if (PassedAttack(_start + PeekTime))
            {
                Worm.Threatening = true;
                Warn();
            }
            Worm.Gaze = (_target - Worm.HeadPosition).Angle();
            _line.Aim(Worm.HeadPosition, (_target - Worm.HeadPosition).Normalized(), t / PeekTime, locked);
            return false;
        }
        if (PassedAttack(_start + strike))
        {
            RemoveLine();
            SoundStrike();
            Worm.Gaze = null;
            Worm.Threatening = false;
            Worm.Pose = "open";
            Worm.Bite.Live = true;
            Stage.Shake(3f, 0.2f);
        }
        if (t < strike + HoldTime)
        {
            if (Worm.Reach(_target, Speed, delta))
                Worm.Bite.Live = false;
            return false;
        }
        if (!Worm.Withdraw(HideSpeed, delta))
            return false;
        if (_left <= 0)
            return true;
        Peek();
        return false;
    }

    private void Peek()
    {
        _left--;
        _start = Elapsed;
        Worm.Emerge(OpenVents()[0]);
        Worm.Pose = "closed";
        _line = Stage.Place(new AimLine(), Worm.HeadPosition);
    }

    protected override void CleanUp()
    {
        RemoveLine();
        base.CleanUp();
    }

    private void RemoveLine()
    {
        if (IsInstanceValid(_line))
            _line.QueueFree();
        _line = null;
    }
}
