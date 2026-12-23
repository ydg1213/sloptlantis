using Godot;

namespace Fisola;

/// <summary>더블 점프. 땅에 닿거나 물에 들어가면 다시 쓸 수 있다.</summary>
public partial class DoubleJumpAbility : Ability
{
    [Export] public int MaxAirJumps = 1;
    [Export] public float JumpVelocity = -253f;

    private int _left;

    public override void _Ready() => _left = MaxAirJumps;

    public override void OnGrounded(MovementContext ctx) => _left = MaxAirJumps;

    public override void OnEnteredWater(MovementContext ctx) => _left = MaxAirJumps;

    public override void OnRespawned() => _left = MaxAirJumps;

    public override bool TryAirJump(MovementContext ctx, out float jumpVelocity)
    {
        jumpVelocity = JumpVelocity;
        if (!Unlocked || _left <= 0)
            return false;

        _left--;
        return true;
    }
}
