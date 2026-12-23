using Godot;

namespace Fisola;

/// <summary>먼 구멍에서 몸을 세우고 뜨거운 물줄기를 뿜는다. 겨눔이 굳으면 줄기 밖으로 비킨다.</summary>
public partial class HotJetMove : VentMove
{
    [Export] public int Jets = 1;
    [Export] public int EnragedJets = 2;
    [Export] public float AimTime = 0.8f;
    [Export] public float LockTime = 0.65f;
    [Export] public float FireTime = 0.55f;
    [Export] public float Thickness = 20f;
    [Export] public float RiseHeight = 42f;
    [Export] public float Recovery = 0.8f;

    private EyeBeam _beam;
    private int _left;
    private float _ended;

    protected override void BeginAttack()
    {
        _left = Enraged ? EnragedJets : Jets;
        _ended = -1f;
        Worm.Emerge(OpenVents()[^1]);
        Worm.Pose = "spray";
    }

    protected override bool Attack(float delta)
    {
        Worm.Reach(Worm.Home.Mouth + new Vector2(0f, -RiseHeight), 150f, delta);
        if (Elapsed < 0.45f)
            return false;
        if (IsInstanceValid(_beam) && !_beam.IsQueuedForDeletion())
        {
            Worm.Gaze = _beam.Rotation;
            return false;
        }
        if (_left > 0)
        {
            Fire();
            return false;
        }
        if (_ended < 0f)
        {
            _ended = Elapsed;
            Worm.Pose = "closed";
            Worm.Gaze = null;
        }
        return Elapsed > _ended + Recovery;
    }

    private void Fire()
    {
        _left--;
        Worm.Pose = "spray";
        _beam = Stage.Place(new EyeBeam
        {
            Stage = Stage, Eye = Worm.Head, AimTime = AimTime, LockTime = LockTime, FireTime = FireTime, Thickness = Thickness, Damage = 1,
            Glow = new Color(0.95f, 0.45f, 0.25f, 0.55f), Core = new Color(1f, 0.82f, 0.6f),
            Locked = () =>
            {
                Worm.Threatening = true;
                Warn();
            },
            Fired = () =>
            {
                Worm.Threatening = false;
                Worm.Pose = "open";
                SoundStrike();
                Stage.Shake(3f, FireTime);
            },
        }, Worm.HeadPosition);
    }

    protected override void CleanUp()
    {
        if (IsInstanceValid(_beam))
            _beam.QueueFree();
        _beam = null;
        base.CleanUp();
    }
}
