using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 주운 장신구와 장착칸. 자식으로 붙은 Charm이 전체 목록이다.
/// 칸은 BaseSlots개로 시작하고, BonusZones의 구역마다 보스를 하나라도 쓰러뜨리면 하나씩 늘어난다.
/// </summary>
public partial class CharmLoadout : Node, IProgressHolder
{
    [Export] public int BaseSlots = 1;
    /// <summary>보스 수집품 전용 칸.</summary>
    [Export] public int RelicSlots = 1;
    /// <summary>보스를 쓰러뜨리면 칸이 늘어나는 구역의 노드 이름.</summary>
    [Export] public string[] BonusZones { get; set; } = { "Zone2", "Zone4" };

    private readonly List<Charm> _charms = new();
    private int _knownSlots;

    public IReadOnlyList<Charm> Charms => _charms;
    private int CommonSlots => BaseSlots + BonusZones.Count(BossRoom.AnyClearedIn);

    public int SlotsFor(CharmKind kind) => kind == CharmKind.Relic ? RelicSlots : CommonSlots;

    private int Used(CharmKind kind) => _charms.Count(charm => charm.Equipped && charm.Kind == kind);

    public override void _Ready()
    {
        AddToGroup(Groups.ProgressHolders);
        _charms.AddRange(GetChildren().OfType<Charm>());
        _knownSlots = CommonSlots;
        GameSession.FlagRaised += OnFlagRaised;
    }

    public override void _ExitTree() => GameSession.FlagRaised -= OnFlagRaised;

    /// <summary>이름이 같은 장신구를 갖는다. 장착은 따로 해야 한다. 그런 장신구가 없으면 null.</summary>
    public Charm Acquire(StringName charmName)
    {
        var charm = _charms.Find(c => c.Name == charmName);
        charm?.Acquire();
        return charm;
    }

    /// <summary>빈 칸이 없거나 아직 줍지 않았으면 false.</summary>
    public bool TryEquip(Charm charm)
    {
        if (!charm.Owned || (!charm.Equipped && Used(charm.Kind) >= SlotsFor(charm.Kind)))
            return false;
        charm.Equipped = true;
        return true;
    }

    public void Unequip(Charm charm) => charm.Equipped = false;

    public void WriteProgress(SaveData data)
    {
        data.Charms = _charms.Where(charm => charm.Owned).Select(charm => charm.Name.ToString()).ToList();
        data.EquippedCharms = _charms.Where(charm => charm.Equipped).Select(charm => charm.Name.ToString()).ToList();
    }

    public void ReadProgress(SaveData data)
    {
        foreach (var charm in data.Charms)
            Acquire(charm);
        foreach (var charm in _charms.Where(charm => data.EquippedCharms.Contains(charm.Name)))
            TryEquip(charm);
    }

    private void OnFlagRaised()
    {
        int slots = CommonSlots;
        if (slots > _knownSlots)
            GetTree().CallGroup(Groups.Notices, nameof(INoticeBoard.ShowNotice), "장착칸이 늘어났다",
                KeyBindings.Fill($"이제 장신구를 {slots}개까지 장착할 수 있다. {{inventory}} 키로 연다."));
        _knownSlots = slots;
    }
}
