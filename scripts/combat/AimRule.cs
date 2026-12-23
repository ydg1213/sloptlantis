using Godot;

namespace Fisola;

/// <summary>겨눈 곳을 보고 공격이 나갈 방향을 정하는 규칙. 새 규칙은 이 클래스를 상속해 AttackProfile에 넣는다.</summary>
[GlobalClass]
public abstract partial class AimRule : Resource
{
    /// <summary>겨눈 곳이 이보다 가까우면 방향을 알 수 없으므로 보던 쪽으로 공격한다.</summary>
    [Export] public float DeadZone = 4f;

    /// <param name="toTarget">몸에서 겨눈 곳까지.</param>
    /// <param name="facing">지금 보는 쪽(왼쪽 또는 오른쪽).</param>
    /// <returns>길이가 1인 공격 방향.</returns>
    public Vector2 Direct(Vector2 toTarget, Vector2 facing) =>
        toTarget.Length() < DeadZone ? facing : Choose(toTarget);

    protected abstract Vector2 Choose(Vector2 toTarget);
}
