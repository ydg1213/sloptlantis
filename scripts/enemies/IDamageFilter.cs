using Godot;

namespace Fisola;

/// <summary>적이 받는 피해를 줄이거나 막는 부품(방패, 껍데기).</summary>
public interface IDamageFilter
{
    /// <summary>실제로 들어갈 피해량을 돌려준다. 0이면 막아 낸 것이다.</summary>
    int Filter(int amount, Vector2 sourcePosition);
}
