using Godot;

namespace Fisola;

/// <summary>높은 곳에 매달린 스위치. 물방울 탄에 맞으면 Target 문을 열고, 그 뒤로는 계속 열려 있다.</summary>
public partial class ShotSwitch : Area2D, IShootable
{
    [Export] public Door Target { get; set; }
    [Export] public float Radius = 14f;

    private bool _on;

    public override void _Ready()
    {
        ZIndex = 3;
        CollisionLayer = PhysicsLayers.Shootable;
        CollisionMask = 0;
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = Radius } });
        if (GameSession.HasFlag(GameSession.FlagFor(this)))
            TurnOn();
    }

    public void OnShot()
    {
        if (_on)
            return;
        GameSession.Raise(GameSession.FlagFor(this));
        GetTree().CallGroup(Groups.Notices, nameof(INoticeBoard.ShowNotice), "스위치가 눌렸다", "어딘가에서 문이 열렸다.");
        TurnOn();
    }

    private void TurnOn()
    {
        _on = true;
        if (Target != null)
            Target.Closed = false;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(-10f, -8f, 20f, 5f), new Color(0.35f, 0.35f, 0.45f));
        DrawCircle(Vector2.Zero, 7f, Colors.Black);
        DrawCircle(Vector2.Zero, 5.5f, _on ? new Color(0.45f, 1f, 0.6f) : new Color(1f, 0.55f, 0.25f));
    }
}
