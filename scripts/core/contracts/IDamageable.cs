using Godot;

namespace Fisola;

/// <summary>피해를 받을 수 있는 대상.</summary>
public interface IDamageable
{
    /// <summary>반 칸 단위로 피해를 준다. 실제로 피해가 들어갔으면 true.</summary>
    bool TakeDamage(int amount, Vector2 sourcePosition);
}
