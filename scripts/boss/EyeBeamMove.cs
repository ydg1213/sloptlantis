using Godot;

namespace Fisola;

/// <summary>크라켄의 눈이 플레이어를 겨누다가 굳은 뒤 광선을 쏜다. 겨눔이 멈추면 옆으로 피한다.</summary>
public partial class EyeBeamMove : BossMove
{
    /// <summary>광선이 나오는 자리.</summary>
    [Export] public Node2D Eye { get; set; }
    [Export] public int Count = 2;
    [Export] public float Recovery = 0.6f;
    /// <summary>겨눈 자리가 굳은 뒤 쏘기까지의 시간.</summary>
    [Export] public float LockTime = 0.4f;
    /// <summary>눈이 따라 겨누는 동안 나는 소리. WarnSound는 겨눔이 굳는 순간에 난다.</summary>
    [Export] public SoundEffect AimSound { get; set; }

    private EyeBeam _beam;
    private int _fired;
    private float _recovered;

    protected override void OnBegin()
    {
        _fired = 0;
        Fire();
    }

    protected override bool Step(float delta)
    {
        if (IsInstanceValid(_beam) && !_beam.IsQueuedForDeletion())
            return false;
        if (_fired < Count)
        {
            Fire();
            return false;
        }
        _recovered += delta;
        return _recovered > Recovery;
    }

    private void Fire()
    {
        _recovered = 0f;
        _fired++;
        Stage.Sound(AimSound);
        _beam = Stage.Place(new EyeBeam { Stage = Stage, Eye = Eye, LockTime = LockTime, Locked = Warn, Fired = SoundStrike }, Eye.GlobalPosition);
    }

    public override void Cancel()
    {
        if (IsInstanceValid(_beam))
            _beam.QueueFree();
    }
}
