using System;
using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 지금 하고 있는 게임. 시작 화면에서 고른 세이브를 게임 장면으로 넘기고, 그동안 일어난 일의 이름표를 들고 있는다.
/// 이름표는 저장할 때 파일로 옮겨진다.
/// </summary>
public static class GameSession
{
    private static readonly HashSet<string> RaisedFlags = new();

    /// <summary>고른 세이브. 게임 장면을 에디터에서 바로 실행하면 null이고, 그때는 저장하지 않는다.</summary>
    public static SaveData Current { get; private set; }
    public static IReadOnlyCollection<string> Flags => RaisedFlags;

    /// <summary>처음 일어난 일이 기록된 직후 불린다. 듣는 쪽은 장면을 떠날 때 끊어야 한다.</summary>
    public static event Action FlagRaised;

    public static void Begin(SaveData save)
    {
        SaveUpgrade.Apply(save);
        Current = save;
        RaisedFlags.Clear();
        RaisedFlags.UnionWith(save.Flags);
    }

    public static bool HasFlag(string flag) => flag != null && RaisedFlags.Contains(flag);

    public static void Raise(string flag)
    {
        if (flag != null && RaisedFlags.Add(flag))
            FlagRaised?.Invoke();
    }

    /// <summary>
    /// 구역 장면에 놓인 노드의 이름표. 노드 이름은 맵을 고치면 바뀔 수 있어서 종류와 놓인 자리로 만든다.
    /// 게임 도중에 생긴 노드(적이 떨어뜨린 조개 등)는 저장 대상이 아니므로 null.
    /// </summary>
    public static string FlagFor(Node2D node) =>
        node.Owner is Node2D zone
            ? $"{zone.Name}/{node.GetType().Name}@{Mathf.RoundToInt(node.Position.X)},{Mathf.RoundToInt(node.Position.Y)}"
            : null;
}
