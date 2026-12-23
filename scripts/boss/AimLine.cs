using Godot;

namespace Fisola;

/// <summary>곧 돌진해 올 길. 겨누는 동안에는 가늘고, 굳으면 붉고 굵어진다.</summary>
public partial class AimLine : Node2D, IResettable
{
    private const float Length = 700f;
    private float _charge;
    private bool _locked;

    public override void _Ready()
    {
        ZIndex = 5;
        AddToGroup(Groups.Resettable);
    }

    /// <summary>charge는 기가 모인 정도(0~1).</summary>
    public void Aim(Vector2 from, Vector2 direction, float charge, bool locked)
    {
        GlobalPosition = from;
        Rotation = direction.Angle();
        _charge = Mathf.Clamp(charge, 0f, 1f);
        _locked = locked;
        QueueRedraw();
    }

    public void ResetState() => QueueFree();

    public override void _Draw()
    {
        var color = _locked ? new Color(1f, 0.35f, 0.4f, 0.75f) : new Color(0.6f, 1f, 0.95f, 0.15f + 0.3f * _charge);
        DrawLine(new Vector2(26f, 0f), new Vector2(Length, 0f), color, _locked ? 3f : 1f);
        DrawArc(Vector2.Zero, Mathf.Lerp(46f, 24f, _charge), 0f, Mathf.Tau, 28, new Color(color, 0.8f), 2f);
    }
}
