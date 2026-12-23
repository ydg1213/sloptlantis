using Godot;

namespace Fisola;

/// <summary>
/// 닿으면 줍는 보상. 상자에 담긴 것은 상자가 꺼내 줄 때 주워진다. 새 보상은 이 클래스를 상속해 Give만 정하면 된다.
/// 한 번 주우면 사라지고, 부활하거나 이어하기를 해도 다시 나타나지 않는다.
/// </summary>
public abstract partial class Pickup : Area2D
{
    /// <summary>지도에서 묶어 셀 이름. 비워 두면 탐험도에 넣지 않는다.</summary>
    [Export] public string Category { get; set; } = "";
    /// <summary>주웠을 때 화면에 알릴 이름과 설명. 이름이 비면 알리지 않는다.
    /// 설명의 {dash} 같은 자리는 지금 키 이름으로 바뀐다.</summary>
    [Export] public string Title { get; set; } = "";
    [Export] public string Description { get; set; } = "";
    [Export] public float Radius = 9f;
    [Export] public float BobHeight = 2f;

    /// <summary>이미 주운 것이라 곧 사라지면 true.</summary>
    public bool IsTaken { get; private set; }

    private float _time;
    private Node2D _visual;
    private Vector2 _visualHome;
    private string _flag;

    public override void _Ready()
    {
        _flag = GameSession.FlagFor(this);
        if (Category.Length > 0 && _flag != null)
            AddToGroup(Groups.Collectibles);
        if (GameSession.HasFlag(_flag))
        {
            IsTaken = true;
            QueueFree();
            return;
        }

        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = Radius } });
        CollisionMask = PhysicsLayers.Player;
        BodyEntered += OnBodyEntered;
        _visual = GetNodeOrNull<Node2D>("Visual");
        _visualHome = _visual?.Position ?? Vector2.Zero;
        _time = GlobalPosition.X * 0.05f;
    }

    public override void _Process(double delta)
    {
        if (_visual == null)
            return;
        _time += (float)delta * 3f;
        _visual.Position = _visualHome + new Vector2(0f, Mathf.Sin(_time) * BobHeight);
    }

    /// <summary>보상을 준다. 주지 못했으면 false를 돌려주고, 그러면 사라지지 않는다.</summary>
    protected abstract bool Give(ICollector collector);

    /// <summary>상자 안에 넣는다. 보이지 않고 닿아도 주워지지 않는다.</summary>
    public void Seal()
    {
        Hide();
        SetDeferred(Area2D.PropertyName.Monitoring, false);
    }

    /// <summary>숨겨 둔 것을 드러내 닿으면 주워지게 한다.</summary>
    public void Unseal()
    {
        Show();
        SetDeferred(Area2D.PropertyName.Monitoring, true);
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is ICollector collector)
            Collect(collector);
    }

    /// <summary>collector에게 준다. 줬으면 사라진다.</summary>
    public void Collect(ICollector collector)
    {
        if (IsTaken || !Give(collector))
            return;
        IsTaken = true;
        GameSession.Raise(_flag);
        if (Title.Length > 0)
            GetTree().CallGroup(Groups.Notices, nameof(INoticeBoard.ShowNotice), Title, KeyBindings.Fill(Description));
        QueueFree();
    }
}
