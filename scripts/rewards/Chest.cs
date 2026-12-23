using Godot;

namespace Fisola;

/// <summary>
/// 상호작용 키로 여는 상자. 안에 든 보상(Contents)은 따로 놓인 Pickup이고, 상자는 그것을 숨겼다가 꺼내 주기만 한다.
/// 보상을 이미 받았으면 처음부터 열려 있다. 노드 위치가 바닥 가운데다.
/// </summary>
public partial class Chest : Area2D
{
    [Export] public Pickup Contents { get; set; }
    /// <summary>장면이 가로로 늘어선 그림. 첫 장면이 닫힌 모습, 마지막이 다 열린 모습이다.</summary>
    [Export] public Sprite2D Picture { get; set; }
    [Export] public Label Hint { get; set; }
    [Export] public string HintText = "{interact} 열기";
    [Export] public Vector2 TouchArea = new(52f, 36f);
    /// <summary>여는 사람이 상자 가운데에서 떨어져 설 가장 가까운 거리.</summary>
    [Export] public float Reach = 12f;

    [ExportGroup("여는 순서")]
    /// <summary>여는 동작을 시작하고 뚜껑이 들리기까지(초).</summary>
    [Export] public float LidDelay = 0.42f;
    [Export] public float LidTime = 0.4f;
    [Export] public float RiseTime = 0.4f;
    [Export] public float ShowTime = 0.35f;
    [Export] public float RiseHeight = 22f;
    [Export] public Color SparkColor = new(1f, 0.9f, 0.5f);

    public bool IsOpen { get; private set; }

    private Node2D _visitor;

    public override void _Ready()
    {
        AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = TouchArea },
            Position = new Vector2(0f, -TouchArea.Y / 2f),
        });
        CollisionMask = PhysicsLayers.Player;
        BodyEntered += body => SetVisitor(body);
        BodyExited += _ => SetVisitor(null);
        SetVisitor(null);

        IsOpen = Contents == null || Contents.IsTaken;
        if (IsOpen)
            Picture.Frame = Picture.Hframes - 1;
        else
            Contents.Seal();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsOpen || _visitor is not IChestOpener opener || _visitor is not ICollector collector
            || !Input.IsActionJustPressed(InputSetup.Interact) || !opener.BeginOpening(GlobalPosition, Reach))
            return;
        IsOpen = true;
        SetVisitor(_visitor);
        Open(collector);
    }

    /// <summary>여는 사람이 도중에 맞아도 끝까지 열리고 보상도 준다.</summary>
    private void Open(ICollector collector)
    {
        var mouth = GlobalPosition - new Vector2(0f, 10f);
        var tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.TweenInterval(LidDelay);
        tween.TweenProperty(Picture, "frame", Picture.Hframes - 1, LidTime);
        tween.Parallel().TweenCallback(Callable.From(() => Reveal(mouth))).SetDelay(LidTime * 0.4f);
        tween.Parallel().TweenProperty(Contents, "global_position", mouth - new Vector2(0f, RiseHeight), RiseTime)
            .SetDelay(LidTime * 0.4f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenInterval(ShowTime);
        tween.TweenCallback(Callable.From(() => Contents.Collect(collector)));
    }

    private void Reveal(Vector2 mouth)
    {
        Contents.GlobalPosition = mouth;
        Contents.ResetPhysicsInterpolation();
        Contents.Show();
        Splash.Burst(this, Vector2.Up, 14, 60f, SparkColor, gravity: 60f, spread: 60f, at: mouth);
    }

    private void SetVisitor(Node2D visitor)
    {
        _visitor = visitor;
        Hint.Visible = visitor != null && !IsOpen;
        if (Hint.Visible)
            Hint.Text = KeyBindings.Fill(HintText);
    }
}
