using Godot;

namespace Fisola;

/// <summary>
/// 분수 점프. 더블 점프까지 쓴 뒤 공중에서 한 번 더 누르면 물을 뿜으며 크게 솟구친다.
/// Abilities 아래에서 더블 점프보다 뒤에 두어야 더블 점프가 먼저 쓰인다.
/// </summary>
public partial class FountainJumpAbility : Ability
{
    [Export] public float JumpVelocity = -429f;
    [Export] public Color WaterColor = new(0.6f, 0.88f, 1f, 0.9f);

    private bool _ready = true;

    public override void OnGrounded(MovementContext ctx) => _ready = true;

    public override void OnEnteredWater(MovementContext ctx) => _ready = true;

    public override void OnRespawned() => _ready = true;

    public override bool TryAirJump(MovementContext ctx, out float jumpVelocity)
    {
        jumpVelocity = JumpVelocity;
        if (!Unlocked || !_ready)
            return false;

        _ready = false;
        // 키를 일찍 떼도 끝까지 솟구치게 한다.
        ctx.JumpCutLockTime = 0.4f;
        SpawnSpray(ctx.Body);
        return true;
    }

    private void SpawnSpray(Node2D body)
    {
        var spray = new CpuParticles2D
        {
            Amount = 24,
            Lifetime = 0.45,
            OneShot = true,
            Explosiveness = 0.7f,
            Direction = Vector2.Down,
            Spread = 22f,
            InitialVelocityMin = 90f,
            InitialVelocityMax = 170f,
            Gravity = new Vector2(0f, 300f),
            ScaleAmountMin = 1.5f,
            ScaleAmountMax = 3f,
            Color = WaterColor,
            Position = new Vector2(0f, 8f),
            Emitting = true,
        };
        body.AddChild(spray);
        spray.Finished += spray.QueueFree;
    }
}
