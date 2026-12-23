using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>구역들의 탐험 기록을 꺼내 보는 곳. 지도 화면과 지도상인이 쓴다.</summary>
public interface IAtlas
{
    IReadOnlyList<ZoneSurvey> Zones { get; }
    /// <summary>그 자리가 속한 구역. 없으면 null.</summary>
    ZoneSurvey ZoneAt(Vector2 globalPosition);
}
