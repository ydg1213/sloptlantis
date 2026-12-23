using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>탐험도에 들어가는 수집요소 하나. 주운 뒤 노드가 사라져도 남아 있도록 값으로 들고 있는다.</summary>
public sealed record Collectible(string Flag, string Category, Vector2 Position)
{
    public bool IsCollected => GameSession.HasFlag(Flag);
}

/// <summary>
/// 구역 하나의 탐험 기록: 화면에 들어온 칸, 수집요소, 보스, 지도를 가졌는지. 탐험도를 계산해 준다.
/// </summary>
public sealed class ZoneSurvey
{
    private readonly bool[] _seen;
    private readonly ExplorationRules _rules;

    public ZoneSurvey(ZoneArea area, ZoneTerrain terrain, ExplorationRules rules,
        IReadOnlyList<Collectible> collectibles, IReadOnlyList<BossRoom> bossRooms, IReadOnlyList<SavePoint> savePoints)
    {
        Area = area;
        Terrain = terrain;
        _rules = rules;
        Collectibles = collectibles;
        BossRooms = bossRooms;
        SavePoints = savePoints;
        _seen = new bool[terrain.Counted.Length];
    }

    public ZoneArea Area { get; }
    public ZoneTerrain Terrain { get; }
    public IReadOnlyList<Collectible> Collectibles { get; }
    public IReadOnlyList<BossRoom> BossRooms { get; }
    public IReadOnlyList<SavePoint> SavePoints { get; }

    public string Id => Area.ZoneId;
    public bool HasMap => Area.MapOpenFromStart || GameSession.HasFlag(MapFlag);
    public int SeenTotal { get; private set; }
    public float SeenRatio => Terrain.CountedTotal == 0 ? 1f : SeenTotal / (float)Terrain.CountedTotal;
    public int CollectedTotal => Collectibles.Count(item => item.IsCollected);
    public int BossesCleared => BossRooms.Count(room => room.IsCleared);

    /// <summary>탐험도(0~100).</summary>
    public float Percent => _rules.Percent(SeenRatio, CollectedTotal, Collectibles.Count, BossesCleared, BossRooms.Count);

    private string MapFlag => $"{Id}/Map";

    public void GrantMap() => GameSession.Raise(MapFlag);

    public bool IsSeen(int cell) => _seen[cell];

    /// <summary>화면 범위(전역 좌표)에 가운데가 들어온 칸을 모두 본 것으로 적는다.</summary>
    public void MarkSeen(Rect2 view)
    {
        const float size = ZoneTerrain.TileSize * ZoneTerrain.CellTiles;
        var from = (view.Position - Area.Bounds.Position) / size - Vector2.One * 0.5f;
        var to = (view.End - Area.Bounds.Position) / size - Vector2.One * 0.5f;
        for (int row = Mathf.Max(0, Mathf.CeilToInt(from.Y)); row <= Mathf.Min(Terrain.Rows - 1, Mathf.FloorToInt(to.Y)); row++)
        {
            for (int column = Mathf.Max(0, Mathf.CeilToInt(from.X)); column <= Mathf.Min(Terrain.Columns - 1, Mathf.FloorToInt(to.X)); column++)
                Mark(row * Terrain.Columns + column);
        }
    }

    /// <summary>본 칸을 세이브에 넣을 글자로 바꾼다.</summary>
    public string WriteSeen()
    {
        var bytes = new byte[(_seen.Length + 7) / 8];
        for (int i = 0; i < _seen.Length; i++)
        {
            if (_seen[i])
                bytes[i / 8] |= (byte)(1 << (i % 8));
        }
        return $"{Terrain.Columns}x{Terrain.Rows}:{Convert.ToBase64String(bytes)}";
    }

    /// <summary>세이브의 글자를 다시 읽는다. 그사이 구역 크기가 바뀌어 맞지 않으면 처음부터 다시 적는다.</summary>
    public void ReadSeen(string text)
    {
        string head = $"{Terrain.Columns}x{Terrain.Rows}:";
        var bytes = new byte[(_seen.Length + 7) / 8];
        if (text == null || !text.StartsWith(head) || !Convert.TryFromBase64String(text[head.Length..], bytes, out int length) || length != bytes.Length)
            return;
        for (int i = 0; i < _seen.Length; i++)
        {
            if ((bytes[i / 8] & (1 << (i % 8))) != 0)
                Mark(i);
        }
    }

    private void Mark(int cell)
    {
        if (_seen[cell])
            return;
        _seen[cell] = true;
        if (Terrain.Counted[cell])
            SeenTotal++;
    }
}
