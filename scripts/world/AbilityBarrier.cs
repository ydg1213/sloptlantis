using Godot;

namespace Fisola;

/// <summary>
/// 능력이 없으면 지나갈 수 없는 장막. 피해를 버티며 지나는 일이 없도록 아예 밀어낸다.
/// 능력을 가진 대상이 닿으면 열리고, 그 뒤로는 막지 않는다. 노드 위치가 왼쪽 위 모서리다.
/// </summary>
[Tool]
public partial class AbilityBarrier : StaticBody2D
{
    public enum BarrierLook { Pressure, Poison }

    [Export] public Vector2 Size = new(64f, 64f);
    [Export] public StringName AbilityName = "PressureScale";
    [Export] public BarrierLook Look = BarrierLook.Pressure;

    private CollisionShape2D _shape;
    private bool _open;
    private float _time;

    public override void _Ready()
    {
        ZIndex = 4;
        CollisionLayer = PhysicsLayers.World;
        _shape = RectCollision.Attach(this, Size);
        if (Engine.IsEditorHint())
            return;

        var feeler = new Area2D { CollisionLayer = 0, CollisionMask = PhysicsLayers.Player, Position = Vector2.One * -10f };
        RectCollision.Attach(feeler, Size + Vector2.One * 20f);
        feeler.BodyEntered += OnTouched;
        AddChild(feeler);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    private void OnTouched(Node2D body)
    {
        if (_open || body is not IAbilityHolder holder)
            return;
        if (holder.HasAbility(AbilityName))
        {
            _open = true;
            _shape.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            return;
        }
        var (title, text) = Look == BarrierLook.Pressure
            ? ("수압이 너무 강하다", "지금 몸으로는 더 내려갈 수 없다.")
            : ("해파리 떼가 길을 막고 있다", "독이 너무 강해서 다가갈 수 없다.");
        GetTree().CallGroup(Groups.Notices, nameof(INoticeBoard.ShowNotice), title, text);
    }

    public override void _Draw()
    {
        float strength = _open ? 0.3f : 1f;
        var area = new Rect2(Vector2.Zero, Size);
        if (Look == BarrierLook.Pressure)
        {
            DrawRect(area, new Color(0.02f, 0.03f, 0.2f, 0.8f * strength));
            for (int i = 0; i < 6; i++)
            {
                float y = Mathf.PosMod(_time * 22f + i * Size.Y / 6f, Size.Y);
                DrawLine(new Vector2(0f, y), new Vector2(Size.X, y), new Color(0.35f, 0.45f, 0.95f, 0.6f * strength), 1.5f);
            }
            return;
        }

        DrawRect(area, new Color(0.55f, 0.2f, 0.75f, 0.3f * strength));
        for (int i = 0; i < 7; i++)
        {
            var at = new Vector2(Mathf.PosMod(i * 27f + 9f, Size.X - 12f) + 6f, Mathf.PosMod(i * 41f + Mathf.Sin(_time * 1.5f + i) * 5f, Size.Y - 14f) + 5f);
            var color = new Color(0.95f, 0.6f, 1f, 0.9f * strength);
            DrawCircle(at, 5f, color);
            for (int k = -1; k <= 1; k++)
                DrawLine(at + new Vector2(k * 3f, 3f), at + new Vector2(k * 3f + Mathf.Sin(_time * 3f + i + k) * 2f, 12f), color, 1f);
        }
    }
}
