using Godot;

namespace Fisola;

/// <summary>
/// 적의 판단. 플레이어의 키 입력 자리에 들어가 이동 상태에 방향을 넘긴다.
/// 새 행동은 이 클래스를 상속해 Think만 정하면 된다.
/// </summary>
public abstract partial class EnemyBrain : Node, IMovementInput, IThreat, IAttacker
{
    public Vector2 Direction { get; protected set; }
    public virtual bool JumpPressed => false;
    public bool JumpReleased => false;

    /// <summary>값이 있으면 이동 상태를 건너뛰고 이 속도로 움직인다(덮치기).</summary>
    public virtual Vector2? Burst => null;
    public virtual bool IsThreatening => false;
    public virtual bool IsAttacking => Burst != null;

    /// <summary>바라보는 쪽. 오른쪽이 1, 왼쪽이 -1.</summary>
    public float Facing { get; protected set; } = 1f;

    protected Vector2 Home { get; private set; }

    public virtual void Setup(CharacterBody2D body) => Home = body.GlobalPosition;

    /// <summary>주인이 매 물리 프레임 부른다.</summary>
    public void Tick(CharacterBody2D body, float delta)
    {
        Think(body, delta);
        if (Mathf.Abs(Direction.X) > 0.1f)
            Facing = Mathf.Sign(Direction.X);
    }

    /// <summary>되살아날 때 하던 행동을 잊는다.</summary>
    public virtual void Restart() => Direction = Vector2.Zero;

    protected abstract void Think(CharacterBody2D body, float delta);
}
