using Godot;

namespace Fisola;

/// <summary>
/// 몸이 움직이는 방향으로 스프라이트를 좌우 반전한다. 멈추면 마지막 방향을 유지한다.
/// </summary>
public partial class SpriteFacing : Node
{
    [Export] public CharacterBody2D Body { get; set; }
    [Export] public AnimatedSprite2D Sprite { get; set; }
    /// <summary>원본 그림이 오른쪽을 보고 있으면 true.</summary>
    [Export] public bool ArtFacesRight { get; set; } = true;
    /// <summary>이 속도보다 느리면 방향을 바꾸지 않는다.</summary>
    [Export] public float Threshold { get; set; } = 5f;

    public bool FacingRight { get; private set; } = true;

    private bool _held;

    /// <summary>Release를 부를 때까지 움직임과 상관없이 한쪽만 보게 한다.</summary>
    public void Hold(bool right)
    {
        _held = true;
        FacingRight = right;
    }

    public void Release() => _held = false;

    public override void _PhysicsProcess(double delta)
    {
        if (Body == null || Sprite == null)
            return;

        float vx = Body.Velocity.X;
        if (!_held && Mathf.Abs(vx) > Threshold)
            FacingRight = vx > 0f;
        Sprite.FlipH = FacingRight != ArtFacesRight;
    }
}
