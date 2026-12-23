using Godot;

namespace Fisola;

/// <summary>강한 해류에 떠밀리는 대상.</summary>
public interface ICurrentRider
{
    /// <summary>해류 속에 있는 동안 매 물리 프레임 불린다.</summary>
    void Push(Vector2 flow);
}
