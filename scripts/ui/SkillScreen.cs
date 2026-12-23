using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// K키로 여닫는 스킬 화면. 노드에 마우스를 올리거나 방향키로 고르고, 클릭이나 상호작용 키로 찍는다.
/// 초기화는 세이브 포인트 가까이에서만 되고, 실수로 누르지 않도록 두 번 눌러야 한다.
/// </summary>
public partial class SkillScreen : PausingScreen
{
    private const Key ResetKey = Key.R;

    private SkillBoard _board;
    private Label _points;
    private Label _name;
    private Label _detail;
    private Label _state;
    private Label _hint;
    private Button _reset;
    private ISkillBook _book;
    private bool _confirming;

    public override void _Ready()
    {
        base._Ready();
        _board = GetNode<SkillBoard>("Page/Root/Board");
        _points = GetNode<Label>("Page/Root/Points");
        _name = GetNode<Label>("Page/Root/Info/Name");
        _detail = GetNode<Label>("Page/Root/Info/Detail");
        _state = GetNode<Label>("Page/Root/Info/State");
        _hint = GetNode<Label>("Page/Root/Hint");
        _reset = GetNode<Button>("Page/Root/Reset");
        _reset.Pressed += TryReset;
        _board.Picked += Learn;
        _board.SelectionChanged += _ => Refresh();
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsEcho())
            return;
        if (!Visible)
        {
            if (!@event.IsActionPressed(InputSetup.Skills) || !Open())
                return;
        }
        else if (@event.IsActionPressed(InputSetup.Skills) || @event.IsActionPressed("ui_cancel"))
            Close();
        else if (@event.IsActionPressed(InputSetup.MoveLeft))
            _board.Move(Vector2.Left);
        else if (@event.IsActionPressed(InputSetup.MoveRight))
            _board.Move(Vector2.Right);
        else if (@event.IsActionPressed(InputSetup.MoveUp))
            _board.Move(Vector2.Up);
        else if (@event.IsActionPressed(InputSetup.MoveDown))
            _board.Move(Vector2.Down);
        else if (@event.IsActionPressed(InputSetup.Interact) || @event.IsActionPressed("ui_accept"))
            Learn(_board.Selected);
        else if (@event is InputEventKey { Pressed: true, PhysicalKeycode: ResetKey })
            TryReset();
        else
            return;
        GetViewport().SetInputAsHandled();
    }

    private bool Open()
    {
        _book = GetTree().GetFirstNodeInGroup(Groups.SkillBook) as ISkillBook;
        if (_book == null || !TryOpen())
            return false;
        _hint.Text = KeyBindings.Fill("클릭 또는 {interact} 찍기   {skills} 닫기");
        _board.Show(_book);
        return true;
    }

    private void Learn(Skill skill)
    {
        if (skill != null && _book.TryLearn(skill))
            Refresh();
    }

    private void TryReset()
    {
        if (!_book.CanReset)
            return;
        if (!_confirming)
        {
            _confirming = true;
            _reset.Text = "한 번 더 누르면 초기화";
            return;
        }
        _book.TryReset();
        Refresh();
    }

    private void Refresh()
    {
        _confirming = false;
        _points.Text = $"스킬포인트 {_book.FreePoints}";
        _reset.Disabled = !_book.CanReset;
        _reset.Text = _book.CanReset || !_book.Skills.Any(skill => skill.Learned && !skill.IsInnate) ? "R 초기화" : "초기화는 세이브 포인트 근처에서";
        if (_board.Selected is not { } skill)
            return;
        _name.Text = skill.DisplayName;
        _detail.Text = KeyBindings.Fill(skill.Description);
        string obstacle = _book.Obstacle(skill);
        _state.Text = skill.IsInnate ? "처음부터 할 수 있다" : skill.Learned ? "찍었다" : obstacle.Length > 0 ? $"필요 포인트 {skill.Cost}   {obstacle}" : $"필요 포인트 {skill.Cost}   찍을 수 있다";
    }
}
