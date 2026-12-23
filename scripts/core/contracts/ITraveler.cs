using Godot;

namespace Fisola;

/// <summary>구역 문을 지나 다른 곳으로 옮겨질 수 있는 대상.</summary>
public interface ITraveler
{
    void TravelTo(Vector2 globalPosition);
}
