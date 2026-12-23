using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 어떤 키가 어떤 기능을 하는지. 기능마다 키보드나 마우스 버튼을 두 개까지 둔다. 패드 버튼은 바꾸지 않는다.
/// </summary>
public static class KeyBindings
{
    public const int SlotCount = 2;

    /// <summary>바꿀 수 있는 기능과 설정 화면에 보일 이름.</summary>
    public static readonly IReadOnlyList<(string Action, string Label)> Rebindable = new[]
    {
        (InputSetup.MoveLeft, "왼쪽"), (InputSetup.MoveRight, "오른쪽"),
        (InputSetup.MoveUp, "위"), (InputSetup.MoveDown, "아래"),
        (InputSetup.Jump, "점프"), (InputSetup.Attack, "공격"),
        (InputSetup.Shoot, "물방울 탄"), (InputSetup.Dash, "수류 대시"), (InputSetup.Sonar, "에코 소나"),
        (InputSetup.Interact, "대화"), (InputSetup.Map, "지도"), (InputSetup.Inventory, "인벤토리"),
        (InputSetup.Skills, "스킬"),
    };

    private static readonly Dictionary<string, InputEvent[]> Defaults = new();
    private static readonly Dictionary<string, InputEvent[]> Current = new();

    /// <summary>입력 맵에 등록된 키를 기본값으로 기억한다. 키를 바꾸기 전에 한 번 부른다.</summary>
    public static void CaptureDefaults()
    {
        foreach (var (action, _) in Rebindable)
        {
            var events = InputMap.ActionGetEvents(action).Where(e => e is not InputEventJoypadButton and not InputEventJoypadMotion);
            Defaults[action] = events.Concat(new InputEvent[SlotCount]).Take(SlotCount).ToArray();
            Current[action] = (InputEvent[])Defaults[action].Clone();
        }
    }

    /// <summary>
    /// 키를 바꾼다. 다른 기능이 쓰던 키면 두 키를 맞바꾼다.
    /// 맞바꾸면 그 기능에 남는 키가 없을 때는 바꾸지 않고 false와 그 기능의 이름을 돌려준다.
    /// </summary>
    public static bool TryAssign(string action, int slot, InputEvent wanted, out string owner)
    {
        owner = null;
        string code = Encode(wanted);
        var before = Current[action][slot];
        foreach (var (other, label) in Rebindable)
        {
            int taken = Array.FindIndex(Current[other], e => Encode(e) == code);
            if (taken < 0)
                continue;
            if (before == null && other != action && Current[other].Count(e => e != null) == 1)
            {
                owner = label;
                return false;
            }
            Current[other][taken] = before;
            Apply(other);
            break;
        }
        Current[action][slot] = Decode(code);
        Apply(action);
        return true;
    }

    public static void ResetAll()
    {
        foreach (var (action, _) in Rebindable)
        {
            Current[action] = (InputEvent[])Defaults[action].Clone();
            Apply(action);
        }
    }

    /// <summary>키 이름. 비어 있는 칸은 빈 문자열.</summary>
    public static string LabelOf(string action, int slot) => Describe(Current[action][slot]);

    /// <summary>기능의 대표 키 이름. 안내 문구에 쓴다.</summary>
    public static string LabelOf(string action) =>
        Describe(Current.TryGetValue(action, out var events) ? events.FirstOrDefault(e => e != null) : null);

    /// <summary>글 속의 {dash} 같은 자리를 지금 키 이름으로 바꾼다.</summary>
    public static string Fill(string text)
    {
        if (text.Contains('{'))
        {
            foreach (var (action, _) in Rebindable)
                text = text.Replace($"{{{action}}}", LabelOf(action));
        }
        return text;
    }

    /// <summary>키보드 키나 마우스 버튼처럼 기능에 붙일 수 있는 입력인지.</summary>
    public static bool IsAssignable(InputEvent input) => Encode(input).Length > 0;

    // ---------- 설정 파일에 적는 모양 ----------

    public static string Export(string action) => string.Join(",", Current[action].Select(Encode));

    /// <summary>설정 파일의 값을 읽는다. 알아볼 수 있는 키가 하나도 없으면 기본값을 그대로 둔다.</summary>
    public static void Import(string action, string saved)
    {
        var events = saved.Split(',').Select(Decode).Concat(new InputEvent[SlotCount]).Take(SlotCount).ToArray();
        if (events.All(e => e == null))
            return;
        Current[action] = events;
        Apply(action);
    }

    private static string Encode(InputEvent input) => input switch
    {
        InputEventKey key when PhysicalOf(key) is var code && code != Key.None && code != Key.Escape => $"key:{(long)code}",
        InputEventMouseButton { ButtonIndex: not (MouseButton.None or MouseButton.WheelUp or MouseButton.WheelDown
            or MouseButton.WheelLeft or MouseButton.WheelRight) } mouse => $"mouse:{(long)mouse.ButtonIndex}",
        _ => "",
    };

    private static InputEvent Decode(string text)
    {
        var parts = text.Split(':');
        if (parts.Length != 2 || !long.TryParse(parts[1], out long code) || code <= 0)
            return null;
        return parts[0] switch
        {
            "key" => new InputEventKey { PhysicalKeycode = (Key)code },
            "mouse" => new InputEventMouseButton { ButtonIndex = (MouseButton)code },
            _ => null,
        };
    }

    private static Key PhysicalOf(InputEventKey key) => key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode;

    private static string Describe(InputEvent input) => input switch
    {
        InputEventMouseButton mouse => mouse.ButtonIndex switch
        {
            MouseButton.Left => "좌클릭",
            MouseButton.Right => "우클릭",
            MouseButton.Middle => "휠클릭",
            _ => $"마우스 {(long)mouse.ButtonIndex}",
        },
        InputEventKey key => key.PhysicalKeycode switch
        {
            Key.Left => "←",
            Key.Right => "→",
            Key.Up => "↑",
            Key.Down => "↓",
            var physical => NameOf(physical),
        },
        _ => "",
    };

    private static string NameOf(Key physical)
    {
        // 자판 배열이 달라도 그 자리에 적힌 글자를 보여 준다.
        var printed = DisplayServer.KeyboardGetKeycodeFromPhysical(physical);
        return OS.GetKeycodeString(printed == Key.None ? physical : printed);
    }

    private static void Apply(string action)
    {
        foreach (var old in InputMap.ActionGetEvents(action))
        {
            if (old is InputEventKey or InputEventMouseButton)
                InputMap.ActionEraseEvent(action, old);
        }
        foreach (var input in Current[action])
        {
            if (input != null)
                InputMap.ActionAddEvent(action, input);
        }
    }
}
