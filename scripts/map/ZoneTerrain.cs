using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 구역의 땅 타일을 읽어 지도에 그릴 구조와 탐험도에 넣을 칸을 정한다. 맵을 에디터에서 고쳐도 실행할 때 다시 읽으므로 따로 손댈 것이 없다.
/// 타일 좌표는 구역 왼쪽 위가 (0, 0)이다.
/// </summary>
public sealed class ZoneTerrain
{
    public const int TileSize = 16;
    /// <summary>탐험 칸 한 변의 타일 수.</summary>
    public const int CellTiles = 4;
    /// <summary>땅 위로 이 높이까지만 탐험 칸으로 친다. 올라갈 수 없는 하늘이 탐험도를 깎지 않게 한다.</summary>
    private const int SkyTiles = 5;

    public int Width { get; }
    public int Height { get; }
    public int Columns { get; }
    public int Rows { get; }
    /// <summary>수면이 있는 타일 줄. 이 줄부터 아래가 물이다.</summary>
    public int SeaRow { get; }
    /// <summary>탐험도에 넣는 칸인지. 길이는 Columns x Rows.</summary>
    public bool[] Counted { get; }
    public int CountedTotal { get; }

    private readonly bool[,] _solid;
    private readonly bool[,] _inPlainSight;

    /// <param name="starts">플레이어가 설 수 있는 자리(전역 좌표).</param>
    /// <param name="hidden">숨은 통로의 범위(전역 좌표).</param>
    public ZoneTerrain(ZoneArea area, IEnumerable<Vector2> starts, IEnumerable<Rect2> hidden)
    {
        var bounds = area.Bounds;
        Width = Mathf.CeilToInt(bounds.Size.X / TileSize);
        Height = Mathf.CeilToInt(bounds.Size.Y / TileSize);
        Columns = Mathf.CeilToInt(Width / (float)CellTiles);
        Rows = Mathf.CeilToInt(Height / (float)CellTiles);
        SeaRow = Mathf.RoundToInt((area.SeaLevel - bounds.Position.Y) / TileSize);
        Counted = new bool[Columns * Rows];

        _solid = new bool[Width, Height];
        var shift = Vector2I.Zero;
        if (area.Ground != null)
        {
            shift = (Vector2I)((bounds.Position - area.Ground.GlobalPosition) / TileSize).Round();
            foreach (var tile in area.Ground.GetUsedCells())
            {
                var at = tile - shift;
                if (Contains(at))
                    _solid[at.X, at.Y] = true;
            }
        }

        var seeds = new List<Vector2I>();
        foreach (var start in starts)
            seeds.Add((Vector2I)((start - bounds.Position) / TileSize).Floor());

        var reachable = Flood(seeds, new bool[Width, Height]);
        var walls = new bool[Width, Height];
        foreach (var rect in hidden)
        {
            var from = (Vector2I)((rect.Position - bounds.Position) / TileSize).Round();
            var to = (Vector2I)((rect.End - bounds.Position) / TileSize).Round();
            for (int x = from.X; x < to.X; x++)
                for (int y = from.Y; y < to.Y; y++)
                    if (Contains(new Vector2I(x, y)))
                        walls[x, y] = true;
        }
        _inPlainSight = Flood(seeds, walls);
        CountedTotal = CountCells(reachable);
    }

    public bool Contains(Vector2I tile) => tile.X >= 0 && tile.Y >= 0 && tile.X < Width && tile.Y < Height;

    public bool IsSolid(int x, int y) => _solid[x, y];

    /// <summary>비어 있지만 숨은 통로를 지나야 갈 수 있는 곳. 직접 보기 전에는 지도에 바위로 그린다.</summary>
    public bool IsSecret(int x, int y) => !_solid[x, y] && y >= SeaRow && !_inPlainSight[x, y];

    public int CellOf(int x, int y) => y / CellTiles * Columns + x / CellTiles;

    private int CountCells(bool[,] reachable)
    {
        int total = 0;
        for (int x = 0; x < Width; x++)
        {
            int aboveFloor = SkyTiles + 1;
            for (int y = Height - 1; y >= 0; y--)
            {
                aboveFloor = _solid[x, y] ? 0 : aboveFloor + 1;
                if (!reachable[x, y] || (y < SeaRow && aboveFloor > SkyTiles) || Counted[CellOf(x, y)])
                    continue;
                Counted[CellOf(x, y)] = true;
                total++;
            }
        }
        return total;
    }

    /// <summary>키가 두 타일인 몸이 지나갈 수 있는 곳을 채운다.</summary>
    private bool[,] Flood(List<Vector2I> seeds, bool[,] walls)
    {
        var found = new bool[Width, Height];
        var visited = new bool[Width, Height];
        var queue = new Queue<Vector2I>(seeds);
        bool Open(int x, int y) => y < 0 || (!_solid[x, y] && !walls[x, y]);

        while (queue.TryDequeue(out var at))
        {
            if (!Contains(at) || visited[at.X, at.Y] || !Open(at.X, at.Y) || !Open(at.X, at.Y - 1))
                continue;
            visited[at.X, at.Y] = found[at.X, at.Y] = true;
            if (at.Y > 0)
                found[at.X, at.Y - 1] = true;
            queue.Enqueue(at + Vector2I.Left);
            queue.Enqueue(at + Vector2I.Right);
            queue.Enqueue(at + Vector2I.Up);
            queue.Enqueue(at + Vector2I.Down);
        }
        return found;
    }
}
