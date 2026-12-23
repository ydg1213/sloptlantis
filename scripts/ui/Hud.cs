using Godot;

namespace Fisola;

/// <summary>
/// 화면 UI. 왼쪽 위에 하트 체력, 그 아래에 호흡 게이지, 오른쪽 위에 조개 개수를 둔다.
/// 호흡 게이지는 줄어드는 동안에만 보이고, 25% 아래에서는 화면을 점점 어둡게 한다.
/// </summary>
public partial class Hud : CanvasLayer
{
    [Export] public float LowBreathThreshold = 0.25f;
    [Export] public float MaxDarkness = 0.55f;

    private IHudSource _source;
    private BreathBar _bar;
    private HealthBar _health;
    private ColorRect _darkness;
    private Label _shells;
    private Label _points;
    private ISkillBook _skills;

    public override void _Ready()
    {
        _bar = GetNode<BreathBar>("BreathBar");
        _health = GetNode<HealthBar>("HealthBar");
        _darkness = GetNode<ColorRect>("LowBreathOverlay");
        _shells = GetNode<Label>("ShellCount");
        _points = GetNode<Label>("SkillPoints");
        _bar.Visible = false;
        CallDeferred(MethodName.FindSource);
    }

    private void FindSource()
    {
        _source = GetTree().GetFirstNodeInGroup(Groups.Player) as IHudSource;
        _skills = GetTree().GetFirstNodeInGroup(Groups.SkillBook) as ISkillBook;
    }

    public override void _Process(double delta)
    {
        if (_source == null)
            return;

        _health.SetHealth(_source.Health.Current, _source.Health.Max);

        _shells.Text = $"{_source.Inventory.Shells}";

        // 찍을 수 있는 포인트가 남아 있을 때만 알려 준다.
        int points = _skills?.FreePoints ?? 0;
        _points.Text = points > 0 ? KeyBindings.Fill($"{{skills}} 스킬포인트 {points}") : "";

        float ratio = _source.Breath.Ratio;
        _bar.Visible = ratio < 0.999f;
        _bar.Ratio = ratio;

        float low = ratio < LowBreathThreshold ? 1f - ratio / LowBreathThreshold : 0f;
        _darkness.Color = new Color(0f, 0.02f, 0.08f, low * MaxDarkness);
    }
}
