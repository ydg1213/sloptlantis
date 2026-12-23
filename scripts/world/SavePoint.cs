using Godot;

namespace Fisola;

/// <summary>
/// 세이브 포인트. 노드 위치가 바닥 중앙이다. IRespawnable이 앞에서 상호작용 키를 누르면 켜지고 이곳이 부활 지점이 된다.
/// 한 번 켜면 계속 켜져 있고, 켜 둔 곳에서 다시 누르면 부활 지점만 이곳으로 옮긴다.
/// 파일 저장은 Rested 신호를 듣는 SaveKeeper가, 세이브 포인트 간 이동은 지도 화면이, 겉모습은 SavePointView가 맡는다.
/// IRestable이면 누를 때 체력과 호흡도 회복시킨다.
/// </summary>
[Tool]
public partial class SavePoint : Area2D
{
    /// <summary>부활 지점이 정해지고 회복까지 끝난 뒤에 보낸다.</summary>
    [Signal] public delegate void RestedEventHandler();

    private const string ViewScene = "res://scenes/world/SavePointView.tscn";
    private static readonly Vector2 TouchSize = new(44f, 36f);

    /// <summary>지금 부활 지점인지.</summary>
    public bool IsActive { get; private set; }
    /// <summary>지금 플레이어가 앞에 서 있는지.</summary>
    public bool IsOccupied => _visitor != null;
    /// <summary>켠 적이 있는지. 그래야 이곳으로 이동해 올 수 있다.</summary>
    public bool IsVisited => GameSession.HasFlag(GameSession.FlagFor(this));
    /// <summary>부활하거나 이동해 왔을 때 설 자리.</summary>
    public Vector2 ArrivalPoint => GlobalPosition + new Vector2(0f, -12f);

    private SavePointView _view;
    private Node2D _visitor;

    public override void _Ready()
    {
        AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = TouchSize }, Position = new Vector2(0f, -TouchSize.Y / 2f) });
        _view = GD.Load<PackedScene>(ViewScene).Instantiate<SavePointView>();
        AddChild(_view);

        if (Engine.IsEditorHint())
            return;

        CollisionMask = PhysicsLayers.Player;
        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;
        Refresh();
    }

    public override void _EnterTree()
    {
        if (!Engine.IsEditorHint())
            AddToGroup(Groups.SavePoints);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Engine.IsEditorHint() || _visitor is not IRespawnable respawnable || !Input.IsActionJustPressed(InputSetup.Interact)
            || _visitor is IMotionStatus { IsDown: true })
            return;
        Activate(respawnable);
    }

    public void SetActive(bool active)
    {
        IsActive = active;
        Refresh();
    }

    private void Activate(IRespawnable respawnable)
    {
        bool wasOff = !IsVisited;
        GameSession.Raise(GameSession.FlagFor(this));
        respawnable.SetRespawnPoint(ArrivalPoint);
        (respawnable as IRestable)?.Rest();

        foreach (var node in GetTree().GetNodesInGroup(Groups.SavePoints))
            (node as SavePoint)?.SetActive(false);
        SetActive(true);
        _view.Celebrate(wasOff);
        EmitSignal(SignalName.Rested);
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is not IRespawnable)
            return;
        _visitor = body;
        Refresh();
    }

    private void OnBodyExited(Node2D body)
    {
        if (body != _visitor)
            return;
        _visitor = null;
        Refresh();
    }

    private void Refresh() => _view?.Display(IsVisited, IsActive, IsOccupied);
}
