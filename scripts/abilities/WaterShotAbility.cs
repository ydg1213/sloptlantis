using Godot;

namespace Fisola;

/// <summary>물방울 탄. 보는 쪽으로 쏘고, 위나 아래를 누르고 있으면 그쪽으로 쏜다. 땅 위와 물속에서 모두 쓸 수 있다.</summary>
public partial class WaterShotAbility : Ability
{
    /// <summary>쏘는 몸. IMotionStatus를 구현한 노드.</summary>
    [Export] public Node2D Origin { get; set; }
    [Export] public SpriteFacing Facing { get; set; }
    [Export] public CombatSounds Sounds { get; set; }
    [Export] public int Damage = 1;
    [Export] public float Cooldown = 0.45f;
    [Export] public float Speed = 330f;
    [Export] public float Range = 230f;

    private float _cooldown;

    public override void _PhysicsProcess(double delta)
    {
        _cooldown = Mathf.Max(0f, _cooldown - (float)delta);
        if (!Unlocked || _cooldown > 0f || Origin is not IMotionStatus { IsDown: false } || !Input.IsActionJustPressed(InputSetup.Shoot))
            return;
        _cooldown = Cooldown;

        var direction = Aim();
        var drop = new WaterDrop { Velocity = direction * Speed, Range = Range, Damage = Damage, Landed = Report, Position = Origin.Position + direction * 8f };
        Origin.GetParent().AddChild(drop);
    }

    private void Report(int damage, bool hurt) => Sounds?.Report(damage, hurt);

    private Vector2 Aim()
    {
        if (Input.IsActionPressed(InputSetup.MoveUp))
            return Vector2.Up;
        if (Input.IsActionPressed(InputSetup.MoveDown) && Origin is IMotionStatus { IsGrounded: false })
            return Vector2.Down;
        return Facing == null || Facing.FacingRight ? Vector2.Right : Vector2.Left;
    }
}
