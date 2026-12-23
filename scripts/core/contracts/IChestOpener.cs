using Godot;

namespace Fisola;

/// <summary>상자를 열 수 있는 대상.</summary>
public interface IChestOpener
{
    /// <summary>여는 동작을 시작한다. chest는 상자 바닥의 가운데, reach는 상자 가운데에서 떨어져 설 가장 가까운 거리.
    /// 공중에 있거나 맞고 있어서 지금 열 수 없으면 false.</summary>
    bool BeginOpening(Vector2 chest, float reach);
}
