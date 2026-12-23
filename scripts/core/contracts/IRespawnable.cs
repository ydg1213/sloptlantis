using Godot;

namespace Fisola;

/// <summary>세이브 포인트에서 부활 지점을 정할 수 있는 대상.</summary>
public interface IRespawnable
{
    void SetRespawnPoint(Vector2 globalPosition);
}
