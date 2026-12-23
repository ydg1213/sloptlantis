using Godot;

namespace Fisola;

/// <summary>
/// 상자 열기처럼 제자리에 멈춰서 하는 동작 하나를 맡는다. 동작을 할 자리로 살짝 옮겨 서게 하고,
/// 끝날 때까지 바라보는 방향을 붙잡는다. 동작 길이는 애니메이션의 길이를 따른다.
/// </summary>
public partial class GestureComponent : Node
{
    [Export] public AnimatedSprite2D Sprite { get; set; }
    [Export] public SpriteFacing Facing { get; set; }
    /// <summary>동작을 할 자리로 옮겨 서는 빠르기.</summary>
    [Export] public float StepSpeed = 90f;

    public StringName Animation { get; private set; } = "";
    /// <summary>동작을 새로 시작할 때마다 1씩 늘어난다.</summary>
    public int Serial { get; private set; }
    public bool IsActive => _remaining > 0f;

    private float _remaining;
    private Vector2 _spot;

    public void Play(StringName animation, Vector2 spot, bool faceRight)
    {
        var frames = Sprite.SpriteFrames;
        _remaining = frames.GetFrameCount(animation) / (float)frames.GetAnimationSpeed(animation);
        _spot = spot;
        Animation = animation;
        Serial++;
        Facing.Hold(faceRight);
    }

    public void Tick(float delta)
    {
        if (IsActive && (_remaining -= delta) <= 0f)
            Cancel();
    }

    public void Cancel()
    {
        if (Animation.IsEmpty)
            return;
        _remaining = 0f;
        Animation = "";
        Facing.Release();
    }

    /// <summary>동작을 할 자리로 가는 속도. 다 왔으면 0.</summary>
    public Vector2 StepFrom(Vector2 position, float delta) => (_spot - position).LimitLength(StepSpeed * delta) / delta;
}
