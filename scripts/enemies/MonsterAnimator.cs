using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 몬스터의 그림을 고른다. 같은 적에 붙은 부품이 공격 중이면 attack, 공격 신호를 내면 warn, 나머지는 move를 보여 준다.
/// 바라보는 쪽으로 좌우를 뒤집는 일은 EnemyFacing이 맡는다.
/// </summary>
public partial class MonsterAnimator : Node
{
    private static readonly StringName Move = "move";
    private static readonly StringName Warn = "warn";
    private static readonly StringName Attack = "attack";

    [Export] public CharacterBody2D Body { get; set; }
    [Export] public AnimatedSprite2D Sprite { get; set; }
    /// <summary>걷는 동작 한 바퀴에 나아가는 거리(px). 0이면 움직이는 빠르기와 상관없이 재생한다.</summary>
    [Export] public float StepLength;

    private IThreat[] _threats = System.Array.Empty<IThreat>();
    private IAttacker[] _attackers = System.Array.Empty<IAttacker>();

    public override void _Ready()
    {
        _threats = Body.GetChildren().OfType<IThreat>().ToArray();
        _attackers = Body.GetChildren().OfType<IAttacker>().ToArray();
        Sprite.Play(Move);
        // 같은 몬스터끼리 똑같이 움직이지 않게 시작 장면을 흩어 놓는다.
        Sprite.Frame = (int)(GD.Randi() % (uint)Sprite.SpriteFrames.GetFrameCount(Move));
    }

    public override void _Process(double delta)
    {
        var next = _attackers.Any(part => part.IsAttacking) ? Attack
            : _threats.Any(part => part.IsThreatening) ? Warn
            : Move;
        if (Sprite.Animation != next)
            Sprite.Play(next);
        Sprite.SpeedScale = next == Move && StepLength > 0f ? StepRate() : 1f;
    }

    /// <summary>디딘 발이 미끄러져 보이지 않도록 걷는 빠르기에 맞춘 재생 속도.</summary>
    private float StepRate()
    {
        var frames = Sprite.SpriteFrames;
        float loopTime = frames.GetFrameCount(Move) / (float)frames.GetAnimationSpeed(Move);
        return Mathf.Abs(Body.Velocity.X) / StepLength * loopTime;
    }
}
