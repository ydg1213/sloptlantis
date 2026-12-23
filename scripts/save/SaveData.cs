using System;
using System.Collections.Generic;

namespace Fisola;

/// <summary>세이브 하나에 들어가는 값. JSON 파일로 그대로 저장되므로 값만 두고 동작은 넣지 않는다.</summary>
public class SaveData
{
    /// <summary>파일 형식 번호. 나중에 구조가 바뀌면 올려서 옛 세이브를 구분한다.</summary>
    public int Version { get; set; } = 1;
    /// <summary>세이브 번호. 파일 이름이 된다.</summary>
    public int Slot { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public double PlaySeconds { get; set; }

    /// <summary>false면 아직 세이브 포인트를 켜지 않은 새 게임이라, 장면에 정해 둔 시작 위치를 쓴다.</summary>
    public bool HasPosition { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public string ZoneName { get; set; } = "";

    public int Shells { get; set; }
    public int HealthPieces { get; set; }
    public int BreathPieces { get; set; }
    /// <summary>구슬을 얻은 능력. 쓸 수 있게 연 것은 Skills에 적힌다.</summary>
    public List<string> Abilities { get; set; } = new();
    public List<string> Skills { get; set; } = new();
    public List<string> Charms { get; set; } = new();
    public List<string> EquippedCharms { get; set; } = new();
    /// <summary>구역마다 한 번이라도 화면에 들어온 칸.</summary>
    public Dictionary<string, string> SeenCells { get; set; } = new();
    /// <summary>한 번 일어나면 되돌아가지 않는 일(주운 보상, 열린 통로 등)의 이름표.</summary>
    public List<string> Flags { get; set; } = new();
}
