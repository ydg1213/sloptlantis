using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 스킬포인트와 스킬 노드. 자식으로 붙은 Skill이 전체 목록이다.
/// 얻은 포인트는 따로 세지 않고 일어난 일의 이름표에서 구한다. 그래서 저장하고 이어해도 어긋나지 않는다.
/// </summary>
public partial class SkillTree : Node, ISkillBook, IProgressHolder
{
    /// <summary>새 구역에 처음 들어설 때마다 얻는 포인트. 그 구역의 특수능력 두 개를 늘 열 수 있는 만큼이다.</summary>
    [Export] public int PointsPerZone = 2;
    [Export] public int PointsPerBoss = 2;
    /// <summary>세이브 포인트에서 이 거리 안에 있어야 초기화할 수 있다.</summary>
    [Export] public float ResetDistance = 120f;
    /// <summary>거리를 재는 몸.</summary>
    [Export] public Node2D Body { get; set; }

    private readonly List<Skill> _skills = new();
    private int _knownPoints;

    public IReadOnlyList<Skill> Skills => _skills;
    public int EarnedPoints => GameSession.Flags.Sum(PointsOf);
    public int FreePoints => EarnedPoints - _skills.Where(skill => skill.Learned && !skill.IsInnate).Sum(skill => skill.Cost);
    public bool CanReset => _skills.Any(skill => skill.Learned && !skill.IsInnate) && GetTree().GetNodesInGroup(Groups.SavePoints)
        .OfType<SavePoint>().Any(point => point.GlobalPosition.DistanceTo(Body.GlobalPosition) <= ResetDistance);

    public override void _Ready()
    {
        AddToGroup(Groups.SkillBook);
        AddToGroup(Groups.ProgressHolders);
        _skills.AddRange(GetChildren().OfType<Skill>());
        _knownPoints = EarnedPoints;
        GameSession.FlagRaised += OnFlagRaised;
    }

    public override void _ExitTree() => GameSession.FlagRaised -= OnFlagRaised;

    public Skill Find(StringName skillName) => _skills.Find(skill => skill.Name == skillName);

    public string Obstacle(Skill skill)
    {
        if (skill.Learned)
            return "";
        if (skill.Missing.Length > 0)
            return skill.Missing;
        if (Find(skill.Requires) is { Learned: false } before)
            return $"먼저 '{before.DisplayName}'을(를) 찍어야 한다.";
        return FreePoints < skill.Cost ? $"스킬포인트가 {skill.Cost - FreePoints} 모자란다." : "";
    }

    public bool TryLearn(Skill skill)
    {
        if (skill.Learned || Obstacle(skill).Length > 0)
            return false;
        skill.Learn();
        return true;
    }

    public bool TryReset()
    {
        if (!CanReset)
            return false;
        foreach (var skill in _skills)
            skill.Forget();
        return true;
    }

    public void WriteProgress(SaveData data) =>
        data.Skills = _skills.Where(skill => skill.Learned && !skill.IsInnate).Select(skill => skill.Name.ToString()).ToList();

    public void ReadProgress(SaveData data)
    {
        _knownPoints = EarnedPoints;
        foreach (string name in data.Skills)
            Find(name)?.Learn();
    }

    private int PointsOf(string flag) => Journey.IsEntry(flag) ? PointsPerZone
        : flag.Contains($"/{nameof(BossRoom)}@") ? PointsPerBoss
        : flag.Contains($"/{nameof(SkillPointPickup)}@") ? 1 : 0;

    private void OnFlagRaised()
    {
        int points = EarnedPoints;
        if (points > _knownPoints)
            GetTree().CallGroup(Groups.Notices, nameof(INoticeBoard.ShowNotice), $"스킬포인트 +{points - _knownPoints}",
                KeyBindings.Fill($"{{skills}} 키로 스킬을 찍는다. 남은 포인트 {FreePoints}"));
        _knownPoints = points;
    }
}
