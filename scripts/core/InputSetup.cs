using Godot;

namespace Fisola;

/// <summary>
/// 조작 키를 코드로 등록한다. 프로젝트 설정의 입력 맵에 같은 이름이 이미 있으면 건드리지 않는다.
/// 여기 적힌 키가 기본값이고, 플레이어가 바꾼 키는 KeyBindings가 덮어쓴다.
/// </summary>
public static class InputSetup
{
    public const string MoveLeft = "move_left";
    public const string MoveRight = "move_right";
    public const string MoveUp = "move_up";
    public const string MoveDown = "move_down";
    public const string Jump = "jump";
    public const string Attack = "attack";
    public const string Sonar = "sonar";
    public const string Interact = "interact";
    public const string Map = "map";
    public const string Dash = "dash";
    public const string Shoot = "shoot";
    public const string Inventory = "inventory";
    public const string Skills = "skills";
    /// <summary>메뉴를 여는 키. 설정에서 잘못 바꿔 갇히는 일이 없도록 바꿀 수 없다.</summary>
    public const string Pause = "pause";

    public static void EnsureActions()
    {
        AddAction(MoveLeft, JoyButton.DpadLeft, Of(Key.A), Of(Key.Left));
        AddAction(MoveRight, JoyButton.DpadRight, Of(Key.D), Of(Key.Right));
        AddAction(MoveUp, JoyButton.DpadUp, Of(Key.W), Of(Key.Up));
        AddAction(MoveDown, JoyButton.DpadDown, Of(Key.S), Of(Key.Down));
        AddAction(Jump, JoyButton.A, Of(Key.Space), Of(Key.Z));
        AddAction(Attack, JoyButton.X, Of(MouseButton.Left), Of(Key.X));
        AddAction(Shoot, JoyButton.LeftShoulder, Of(MouseButton.Right), Of(Key.C));
        AddAction(Dash, JoyButton.RightShoulder, Of(Key.Shift));
        AddAction(Sonar, JoyButton.Y, Of(Key.Q));
        AddAction(Interact, JoyButton.B, Of(Key.E));
        AddAction(Map, JoyButton.Back, Of(Key.M));
        AddAction(Inventory, JoyButton.RightStick, Of(Key.I));
        AddAction(Skills, JoyButton.LeftStick, Of(Key.K));
        AddAction(Pause, JoyButton.Start, Of(Key.Escape));
    }

    private static InputEvent Of(Key key) => new InputEventKey { PhysicalKeycode = key };

    private static InputEvent Of(MouseButton button) => new InputEventMouseButton { ButtonIndex = button };

    private static void AddAction(string action, JoyButton button, params InputEvent[] events)
    {
        if (InputMap.HasAction(action))
            return;

        InputMap.AddAction(action);
        foreach (var one in events)
            InputMap.ActionAddEvent(action, one);
        InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = button });
    }
}
