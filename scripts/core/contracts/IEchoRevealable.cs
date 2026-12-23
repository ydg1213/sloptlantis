using Godot;

namespace Fisola;

/// <summary>에코 소나의 음파가 닿으면 드러나는 것.</summary>
public interface IEchoRevealable
{
    /// <summary>음파가 닿았는지 판단할 범위(전역 좌표).</summary>
    Rect2 EchoBounds { get; }
    void Reveal();
}
