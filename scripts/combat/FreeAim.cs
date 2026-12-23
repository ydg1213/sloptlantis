using Godot;

namespace Fisola;

/// <summary>수중 조준: 겨눈 곳으로 곧장. 모든 방향으로 나간다.</summary>
[GlobalClass]
public partial class FreeAim : AimRule
{
    protected override Vector2 Choose(Vector2 toTarget) => toTarget.Normalized();
}
