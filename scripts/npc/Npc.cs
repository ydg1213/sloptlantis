using System;
using Godot;

namespace Fisola;

/// <summary>
/// 말을 걸 수 있는 주민. 가까이 가면 안내가 뜨고, 상호작용 키를 누르면 대화창이 열린다. 대사 속의 {map} 같은 자리는 지금 키 이름으로 바뀐다.
/// 장사 같은 다른 대화는 이 클래스를 상속해 NextLine이나 Talk만 바꾼다. 노드 위치가 바닥 중앙이다.
/// </summary>
public partial class Npc : Area2D
{
    [Signal] public delegate void TalkedEventHandler();

    /// <summary>대화창에 보일 이름. 창의 모습도 이 이름으로 고른다.</summary>
    [Export] public string Speaker { get; set; } = "";
    [Export] public Vector2 TalkArea = new(56f, 40f);
    [Export] public string[] Lines { get; set; } = Array.Empty<string>();
    [Export] public string Hint = "{interact} 대화";
    [Export] public Node2D Bubble { get; set; }
    [Export] public Label BubbleText { get; set; }

    /// <summary>앞에 와 있는 대상. 없으면 null.</summary>
    protected Node2D Visitor { get; private set; }

    private int _line = -1;
    private bool _talking;

    public override void _Ready()
    {
        AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = TalkArea },
            Position = new Vector2(0f, -TalkArea.Y / 2f),
        });
        CollisionMask = PhysicsLayers.Player;
        BodyEntered += SetVisitor;
        BodyExited += _ => SetVisitor(null);
        ShowHint();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_talking || Visitor is not IMotionStatus { IsDown: false, IsGrounded: true } || !Input.IsActionJustPressed(InputSetup.Interact))
            return;
        Talk();
        EmitSignal(SignalName.Talked);
    }

    /// <summary>말을 걸었을 때 하는 일.</summary>
    protected virtual void Talk() => Say(new[] { NextLine() }, Speaker);

    /// <summary>대화창으로 말한다. 다 들으면 플레이어를 풀어 주고 finished를 부른다.</summary>
    protected void Say(string[] lines, string speaker, Action finished = null)
    {
        if (GetTree().GetFirstNodeInGroup(Groups.Dialogue) is not IDialogue dialogue || Visitor is not ICrosser crosser)
            return;
        _talking = true;
        ShowHint();
        PlayerHold.Begin(Visitor, crosser, true);
        dialogue.Say(DialogueLine.Read(Array.ConvertAll(lines, KeyBindings.Fill), speaker), true, () => PlayerHold.End(this, crosser, () =>
        {
            _talking = false;
            ShowHint();
            finished?.Invoke();
        }));
    }

    /// <summary>말을 걸 때마다 보여 줄 다음 대사.</summary>
    protected virtual string NextLine()
    {
        if (Lines.Length == 0)
            return "";
        _line = (_line + 1) % Lines.Length;
        return Lines[_line];
    }

    /// <summary>누가 오거나 떠났을 때 불린다.</summary>
    protected virtual void OnVisitorChanged() { }

    private void SetVisitor(Node2D visitor)
    {
        Visitor = visitor;
        _line = -1;
        ShowHint();
        OnVisitorChanged();
    }

    private void ShowHint()
    {
        if (Bubble == null || BubbleText == null)
            return;
        Bubble.Visible = Visitor != null && !_talking;
        BubbleText.Text = KeyBindings.Fill(Hint);
    }
}
