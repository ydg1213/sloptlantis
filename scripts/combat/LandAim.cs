using Godot;

namespace Fisola;

/// <summary>지상 조준: 왼쪽, 오른쪽, 위 중 겨눈 곳에 가까운 쪽. 아래를 겨누면 좌우 중 하나로 나간다.</summary>
[GlobalClass]
public partial class LandAim : AimRule
{
    /// <summary>바로 위에서 이 각도(도) 안을 겨누면 위로 공격한다.</summary>
    [Export] public float UpwardDegrees = 45f;

    protected override Vector2 Choose(Vector2 toTarget)
    {
        if (Mathf.Abs(toTarget.AngleTo(Vector2.Up)) <= Mathf.DegToRad(UpwardDegrees))
            return Vector2.Up;
        return toTarget.X < 0f ? Vector2.Left : Vector2.Right;
    }
}
