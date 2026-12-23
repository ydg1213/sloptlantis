using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// I키로 여닫는 인벤토리. 주운 장신구를 우클릭해서 장착하거나 해제한다. 키보드로는 위아래로 고르고 Enter나 Space를 누른다.
/// 능력과 조각은 칸을 쓰지 않고 늘 적용되므로 오른쪽에 보여 주기만 한다.
/// </summary>
public partial class InventoryScreen : PausingScreen
{
    [Export] public Color EquippedColor = new(0.55f, 0.95f, 1f);
    [Export] public Color IdleColor = new(0.72f, 0.74f, 0.8f);

    private const int IconWidth = 28;

    private readonly List<(Charm Charm, Button Button)> _rows = new();
    private Container _list;
    private Label _slots;
    private Label _detail;
    private Label _lore;
    private Label _abilities;
    private Label _pieces;
    private Label _hint;
    private ICharmHolder _holder;

    public override void _Ready()
    {
        base._Ready();
        _list = GetNode<Container>("Page/Charms/List");
        _slots = GetNode<Label>("Page/Slots");
        _detail = GetNode<Label>("Page/Detail");
        _lore = GetNode<Label>("Page/Lore");
        _abilities = GetNode<Label>("Page/Abilities/Text");
        _pieces = GetNode<Label>("Page/Pieces");
        _hint = GetNode<Label>("Page/Hint");
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsEcho())
            return;
        if (!Visible)
        {
            if (!@event.IsActionPressed(InputSetup.Inventory) || !TryOpen())
                return;
            Fill();
        }
        else if (@event.IsActionPressed(InputSetup.Inventory) || @event.IsActionPressed("ui_cancel"))
            Close();
        else if (@event.IsActionPressed(InputSetup.MoveUp))
            MoveFocus(-1);
        else if (@event.IsActionPressed(InputSetup.MoveDown))
            MoveFocus(1);
        else
            return;
        GetViewport().SetInputAsHandled();
    }

    private void Fill()
    {
        var player = GetTree().GetFirstNodeInGroup(Groups.Player);
        _holder = player as ICharmHolder;
        foreach (var (_, button) in _rows)
            button.QueueFree();
        _rows.Clear();
        _detail.Text = "아직 주운 장신구가 없다.";
        _lore.Text = "";
        foreach (var charm in _holder?.Charms.Where(charm => charm.Owned) ?? Enumerable.Empty<Charm>())
            AddRow(charm);

        if (player is IAbilityHolder abilities)
            _abilities.Text = string.Join("\n", abilities.Abilities.Where(ability => ability.Unlocked)
                .Select(ability => $"{ability.DisplayName}: {KeyBindings.Fill(ability.Description)}"));
        if (player is IHudSource { Inventory: { } goods })
            _pieces.Text = $"체력 조각 {Pieces(goods.HealthPieces, goods)}   호흡 조각 {Pieces(goods.BreathPieces, goods)}   조개 {goods.Shells}";
        _hint.Text = $"우클릭 장착, 해제   {KeyBindings.LabelOf(InputSetup.Inventory)} 닫기";

        RefreshRows();
        if (_rows.Count > 0)
            _rows[0].Button.GrabFocus();
    }

    private static string Pieces(int count, IReadOnlyInventory goods) =>
        $"{count % goods.PiecesPerUpgrade}/{goods.PiecesPerUpgrade}";

    private void ShowDetail(Charm charm)
    {
        _detail.Text = $"{charm.DisplayName}\n{charm.Description}";
        _lore.Text = charm.Lore;
    }

    private void AddRow(Charm charm)
    {
        var button = new Button { Flat = true, Alignment = HorizontalAlignment.Left, Icon = charm.Icon, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        button.AddThemeConstantOverride("icon_max_width", IconWidth);
        button.AddThemeFontSizeOverride("font_size", 13);
        button.FocusEntered += () => ShowDetail(charm);
        button.MouseEntered += () => button.GrabFocus();
        button.GuiInput += input =>
        {
            if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } && !input.IsActionPressed("ui_accept"))
                return;
            button.AcceptEvent();
            Toggle(charm);
        };
        _list.AddChild(button);
        _rows.Add((charm, button));
    }

    private void Toggle(Charm charm)
    {
        if (charm.Equipped)
            _holder.Unequip(charm);
        else if (!_holder.TryEquip(charm))
        {
            _detail.Text = "장착칸이 가득 찼다.\n장착한 것을 먼저 우클릭해서 해제하자.";
            _lore.Text = "";
            return;
        }
        ShowDetail(charm);
        RefreshRows();
    }

    private void RefreshRows()
    {
        foreach (var (charm, button) in _rows)
        {
            button.Text = charm.Equipped ? $"■ {charm.DisplayName}  (장착)" : $"□ {charm.DisplayName}";
            var color = charm.Equipped ? EquippedColor : IdleColor;
            foreach (var state in new[] { "font_color", "font_focus_color", "font_hover_color" })
                button.AddThemeColorOverride(state, color);
        }
        _slots.Text = $"장착칸 {_rows.Count(row => row.Charm.Equipped)}/{_holder?.CharmSlots ?? 0}";
    }

    private void MoveFocus(int step)
    {
        if (_rows.Count == 0)
            return;
        int now = _rows.FindIndex(row => row.Button.HasFocus());
        _rows[Mathf.PosMod(now + step, _rows.Count)].Button.GrabFocus();
    }
}
