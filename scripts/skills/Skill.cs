using Godot;

namespace Fisola;

/// <summary>
/// 스킬 화면의 노드 하나. 새 효과는 이 클래스를 상속해 Grant와 Revoke만 정하고, 플레이어의 Skills 아래에 노드로 붙인다.
/// 이동을 빠르게 하거나 높이 뛰게 하는 효과는 만들지 않는다. 길을 여는 것은 특수능력뿐이어야 한다.
/// </summary>
public abstract partial class Skill : Node
{
    [Export] public string DisplayName { get; set; } = "";
    /// <summary>{dash} 같은 자리는 지금 키 이름으로 바뀐다.</summary>
    [Export] public string Description { get; set; } = "";
    [Export] public int Cost = 1;
    /// <summary>먼저 찍어야 하는 노드의 이름. 비우면 바로 찍을 수 있다.</summary>
    [Export] public StringName Requires { get; set; } = "";
    /// <summary>화면에서 앞 노드와 선으로만 잇는다. 찍는 조건은 아니다.</summary>
    [Export] public StringName DrawnAfter { get; set; } = "";
    /// <summary>스킬 화면 가운데를 (0, 0)으로 한 자리.</summary>
    [Export] public Vector2 Place { get; set; }
    [Export] public Texture2D Icon { get; set; }

    public bool Learned { get; private set; }
    /// <summary>처음부터 갖고 있어 되돌리지 않는 노드인지.</summary>
    public virtual bool IsInnate => false;
    /// <summary>줄기에 놓인 큰 노드인지.</summary>
    public virtual bool IsMain => false;
    /// <summary>포인트 말고 모자란 것. 없으면 빈 글.</summary>
    public virtual string Missing => "";

    /// <summary>포인트와 조건은 SkillTree가 확인한다.</summary>
    public void Learn()
    {
        if (Learned)
            return;
        Learned = true;
        Grant();
    }

    public void Forget()
    {
        if (!Learned || IsInnate)
            return;
        Learned = false;
        Revoke();
    }

    protected abstract void Grant();

    /// <summary>Grant에서 바꾼 것을 그대로 되돌린다.</summary>
    protected abstract void Revoke();
}
