using Godot;

namespace Fisola;

/// <summary>가만히 있는 동안 무언가가 준비되는 장신구. 상속해서 OnStill만 정한다.</summary>
public abstract partial class StillnessCharm : Charm
{
    [Export] public CharacterBody2D Body { get; set; }
    /// <summary>이만큼 가만히 있을 때마다 한 번씩 효과가 난다(초).</summary>
    [Export] public float Seconds = 6f;
    [Export] public float StillSpeed = 6f;

    private float _still;

    public override void _PhysicsProcess(double delta)
    {
        bool still = Equipped && Body.GetRealVelocity().Length() < StillSpeed && Body is IMotionStatus { IsDown: false } status && status.ActionAnimation.IsEmpty;
        _still = still ? _still + (float)delta : 0f;
        if (_still < Seconds)
            return;
        _still = 0f;
        OnStill();
    }

    protected abstract void OnStill();
}
