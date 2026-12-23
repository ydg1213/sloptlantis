namespace Fisola;

/// <summary>체력을 읽기만 하는 쪽(UI 등)에 보여 주는 면.</summary>
public interface IReadOnlyHealth
{
    int Current { get; }
    int Max { get; }
    bool IsInvincible { get; }
}
