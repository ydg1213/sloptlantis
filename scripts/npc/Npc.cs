using Godot;

namespace Fisola;

/// <summary>
/// 말을 걸 수 있는 주민. 가까이 가면 안내가 뜨고, 상호작용 키를 누를 때마다 대사가 하나씩 넘어간다. 대사 속의 {map} 같은 자리는 지금 키 이름으로 바뀐다.
/// 장사 같은 다른 대화는 이 클래스를 상속해 NextLine만 바꾼다. 노드 위치가 바닥 중앙이다.
/// </summary>
public partial class Npc : Area2D
{
    [Signal] public delegate void TalkedEventHandler();

    [Export] public Vector2 TalkArea = new(56f, 40f);
    [Export] public string[] Lines { get; set; } = System.Array.Empty<string>();
    [Export] public string Hint = "{interact}";
    [Export] public Node2D Bubble { get; set; }
    [Export] public Label BubbleText { get; set; }

    /// <summary>앞에 와 있는 대상. 없으면 null.</summary>
    protected Node2D Visitor { get; private set; }

    private int _line = -1;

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
        ShowText("");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Visitor == null || !Input.IsActionJustPressed(InputSetup.Interact))
            return;
        ShowText(NextLine());
        EmitSignal(SignalName.Talked);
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
        ShowText(visitor != null ? Hint : "");
        OnVisitorChanged();
    }

    private void ShowText(string text)
    {
        if (Bubble == null || BubbleText == null)
            return;
        Bubble.Visible = text.Length > 0;
        BubbleText.Text = KeyBindings.Fill(text);
    }
}
