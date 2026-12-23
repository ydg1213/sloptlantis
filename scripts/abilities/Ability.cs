using Godot;

namespace Fisola;

/// <summary>
/// 능력 하나. 새 능력은 이 클래스를 상속해 필요한 순간만 재정의하고, 플레이어의 Abilities 아래에 노드로 붙인다.
/// 플레이어나 이동 상태 코드는 고치지 않는다.
/// </summary>
public abstract partial class Ability : Node
{
    /// <summary>인벤토리에 보일 이름과 설명. 설명의 {dash} 같은 자리는 지금 키 이름으로 바뀐다.</summary>
    [Export] public string DisplayName { get; set; } = "";
    [Export] public string Description { get; set; } = "";
    /// <summary>쓸 수 있는지. false면 아무 효과도 없다.</summary>
    [Export] public bool Unlocked { get; set; } = true;
    /// <summary>능력 구슬을 얻었는지. 구슬을 얻은 뒤 스킬포인트를 써야 Unlocked가 된다.</summary>
    public bool Found { get; private set; }

    public override void _EnterTree() => Found |= Unlocked;

    public void Find() => Found = true;

    /// <summary>땅에 서 있는 프레임마다 불린다.</summary>
    public virtual void OnGrounded(MovementContext ctx) { }

    /// <summary>물에 들어간 순간 불린다.</summary>
    public virtual void OnEnteredWater(MovementContext ctx) { }

    /// <summary>부활할 때 불린다.</summary>
    public virtual void OnRespawned() { }

    /// <summary>맞거나 쓰러지거나 다른 구역으로 넘어가서 하던 동작이 끊길 때 불린다.</summary>
    public virtual void Interrupt() { }

    /// <summary>
    /// 이동을 대신 맡을지 매 프레임 묻는다. 속도를 직접 정했으면 true를 돌려주고, 그 프레임에는 보통 이동과 공격이 쉰다.
    /// 돌진, 벽타기, 내려찍기처럼 평소 움직임을 잠시 바꾸는 능력이 쓴다.
    /// </summary>
    public virtual bool TryMove(MovementContext ctx, float delta) => false;

    /// <summary>공중에서 점프를 눌렀을 때 불린다. 처리했으면 true와 위쪽 속도를 돌려준다.</summary>
    public virtual bool TryAirJump(MovementContext ctx, out float jumpVelocity)
    {
        jumpVelocity = 0f;
        return false;
    }
}
