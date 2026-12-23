using Godot;

namespace Fisola;

/// <summary>
/// 장착해야 효과가 있는 장신구. 플레이어의 Charms 아래에 노드로 붙인다.
/// 구역을 여는 것은 능력(Ability)뿐이어야 하므로, 장신구에는 이동에 끼어드는 자리를 일부러 두지 않았다.
/// 점프, 달리기, 헤엄, 벽 통과를 바꾸는 효과는 여기에 만들지 않는다.
/// </summary>
public abstract partial class Charm : Node
{
    /// <summary>어느 장착칸을 쓰는지. 보스 수집품은 따로 마련된 칸을 쓴다.</summary>
    [Export] public CharmKind Kind { get; set; }
    [Export] public string DisplayName { get; set; } = "";
    [Export] public string Description { get; set; } = "";

    /// <summary>귀한 장신구에만 붙는 뒷이야기. 효과와는 상관없다. 비워 두면 보이지 않는다.</summary>
    [Export(PropertyHint.MultilineText)] public string Lore { get; set; } = "";

    /// <summary>인벤토리에 보이는 그림.</summary>
    [Export] public Texture2D Icon { get; set; }

    private bool _equipped;

    public bool Owned { get; private set; }

    /// <summary>장착칸 수는 CharmLoadout이 지킨다. 다른 곳에서는 CharmLoadout을 거쳐 바꾼다.</summary>
    public bool Equipped
    {
        get => _equipped;
        set
        {
            if (_equipped == value)
                return;
            _equipped = value;
            if (value)
                OnEquipped();
            else
                OnUnequipped();
        }
    }

    public void Acquire() => Owned = true;

    protected virtual void OnEquipped() { }

    /// <summary>OnEquipped에서 바꾼 것을 그대로 되돌린다.</summary>
    protected virtual void OnUnequipped() { }
}
