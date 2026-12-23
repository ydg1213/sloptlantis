using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 지금 겹친 물 영역들을 기억하고 수면 높이를 알려 준다. 플레이어와 적이 함께 쓴다.
/// 겹친 물이 여러 개면 가장 높은 수면을 쓴다.
/// </summary>
public partial class WaterSensor : Node
{
    private readonly List<IWaterVolume> _volumes = new();

    public bool InWater => _volumes.Count > 0;

    /// <summary>수면의 전역 Y. 물 밖이면 float.MaxValue.</summary>
    public float SurfaceY
    {
        get
        {
            float surface = float.MaxValue;
            foreach (var volume in _volumes)
                surface = Mathf.Min(surface, volume.SurfaceY);
            return surface;
        }
    }

    public void Enter(IWaterVolume volume)
    {
        if (!_volumes.Contains(volume))
            _volumes.Add(volume);
    }

    public void Exit(IWaterVolume volume) => _volumes.Remove(volume);

    /// <summary>주어진 높이가 수면보다 margin 이상 아래인지.</summary>
    public bool IsBelowSurface(float globalY, float margin = 0f) => InWater && globalY > SurfaceY + margin;

    /// <summary>수면에서 잰 깊이. 양수면 수면 아래.</summary>
    public float DepthOf(float globalY) => globalY - SurfaceY;
}
