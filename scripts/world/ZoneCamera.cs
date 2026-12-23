using Godot;

namespace Fisola;

/// <summary>
/// 부모가 들어 있는 구역(ZoneArea)에 맞춰 카메라 한계를 바꾼다. 구역이 없는 방에서는 원래 한계를 그대로 쓴다.
/// </summary>
public partial class ZoneCamera : Camera2D
{
    /// <summary>한 번에 이보다 멀리 옮겨지면 따라가지 않고 바로 옮긴다.</summary>
    [Export] public float JumpDistance = 100f;

    private ZoneArea _zone;
    private Vector2 _lastTarget;
    private float _shake;
    private float _shakeTime;
    private float _shakeLeft;

    public override void _PhysicsProcess(double delta)
    {
        Tremble((float)delta);
        if (GetParent() is not Node2D target)
            return;
        if (_lastTarget.DistanceTo(target.GlobalPosition) > JumpDistance)
            ResetSmoothing();
        _lastTarget = target.GlobalPosition;
        if (_zone != null && _zone.Bounds.HasPoint(target.GlobalPosition))
            return;

        foreach (var node in GetTree().GetNodesInGroup(Groups.Zones))
        {
            if (node is ZoneArea zone && zone.Bounds.HasPoint(target.GlobalPosition))
            {
                Enter(zone);
                return;
            }
        }
    }

    /// <summary>화면을 흔든다. strength는 처음 흔들리는 폭(px)이고 time 동안 잦아든다. 더 센 흔들림이 남아 있으면 그대로 둔다.</summary>
    public void Shake(float strength, float time)
    {
        if (_shakeLeft > 0f && strength < _shake * _shakeLeft / _shakeTime)
            return;
        _shake = strength;
        _shakeTime = _shakeLeft = time;
    }

    private void Tremble(float delta)
    {
        if (_shakeLeft <= 0f)
            return;
        _shakeLeft = Mathf.Max(0f, _shakeLeft - delta);
        float width = _shake * _shakeLeft / _shakeTime;
        // 불규칙해 보이도록 서로 다른 빠르기의 물결을 겹친다.
        float t = _shakeLeft * 60f;
        Offset = new Vector2(Mathf.Sin(t * 1.9f) + Mathf.Sin(t * 3.1f), Mathf.Sin(t * 2.3f + 1f) + Mathf.Sin(t * 3.7f)) * width * 0.5f;
    }

    /// <summary>구역보다 좁은 범위(보스전 등)만 비추게 한다. 위아래 한계는 그대로 둔다.</summary>
    public void Confine(float left, float right)
    {
        LimitLeft = (int)left;
        LimitRight = (int)right;
    }

    /// <summary>Confine을 풀고 다시 구역 전체를 비춘다.</summary>
    public void Release()
    {
        if (_zone != null)
            SetLimits(_zone.Bounds);
    }

    private void Enter(ZoneArea zone)
    {
        _zone = zone;
        SetLimits(zone.Bounds);
        ResetSmoothing();
    }

    private void SetLimits(Rect2 bounds)
    {
        LimitLeft = (int)bounds.Position.X;
        LimitTop = (int)bounds.Position.Y;
        LimitRight = (int)bounds.End.X;
        LimitBottom = (int)bounds.End.Y;
    }
}
