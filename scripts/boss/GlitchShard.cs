using Godot;

namespace Fisola;

/// <summary>떨어지는 글리치 수정. 맞는 범위는 탄과 같은 원이다.</summary>
public partial class GlitchShard : EnemyShot
{
    public SpriteFrames Art { get; set; }
    public StringName Animation { get; set; }

    public GlitchShard()
    {
        Radius = 6f;
    }

    public override void _Ready()
    {
        base._Ready();
        GlitchPaint.Play(this, Art, Animation);
    }

    public override void _Draw()
    {
        // 그림이 대신하므로 탄의 동그라미는 그리지 않는다.
    }
}
