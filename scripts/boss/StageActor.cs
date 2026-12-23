using Godot;

namespace Fisola;

/// <summary>연출 장면에서 보스 대신 움직이는 배우. 겉모습은 보스와 같지만 부딪히거나 다치지 않는다. 노드 위치가 몸의 가운데다.</summary>
public partial class StageActor : Node2D
{
    public StringName Pose { get; set; } = "";
    public bool Trailing { get; set; }
    public AnimatedSprite2D Sprite { get; private set; }

    private PoseAnimator _animator;
    private float _trail;

    public static StageActor Of(BossFighter model, StringName pose)
    {
        var sprite = new AnimatedSprite2D
        {
            SpriteFrames = model.Sprite.SpriteFrames,
            Position = model.Sprite.Position,
            Offset = model.Sprite.Offset,
            Scale = new Vector2(model.Sprite.Scale.Y, model.Sprite.Scale.Y),
            FlipH = model.Facing < 0f,
        };
        var actor = new StageActor { Pose = pose, Sprite = sprite, ZIndex = model.ZIndex };
        actor.AddChild(sprite);
        return actor;
    }

    public void Face(float x)
    {
        if (Mathf.Abs(x - GlobalPosition.X) > 2f)
            Sprite.FlipH = x < GlobalPosition.X;
    }

    public override void _Ready() => _animator = new PoseAnimator(Sprite);

    public override void _PhysicsProcess(double delta)
    {
        _animator.Show(Pose);
        _trail += (float)delta;
        if (!Trailing || _trail < 0.05f)
            return;
        _trail = 0f;
        AfterImage.Of(Sprite);
    }
}
