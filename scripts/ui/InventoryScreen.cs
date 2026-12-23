using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// I키로 여닫는 인벤토리. 주운 장신구를 우클릭해서 장착하거나 해제한다. 키보드로는 방향키로 고르고 Enter나 Space를 누른다.
/// 보통 장신구와 보스 수집품은 칸이 따로 있다. 능력과 조각은 칸을 쓰지 않으므로 오른쪽에 보여 주기만 한다.
/// </summary>
public partial class InventoryScreen : PausingScreen
{
    private const string EmptyCell = "Cell";
    private const string EquippedCell = "CellEquipped";
    private const string RelicCell = "CellRelic";
    private const int IconWidth = 28;
    private const int CellSize = 36;

    private readonly List<(Charm Charm, Button Button)> _cells = new();
    private readonly Dictionary<CharmKind, (Container Slots, Container Items, Label Count)> _shelves = new();
    private TextureRect _icon;
    private Label _name;
    private Label _detail;
    private Label _lore;
    private Label _abilities;
    private Label _pieces;
    private Label _hint;
    private ICharmHolder _holder;

    public override void _Ready()
    {
        base._Ready();
        _shelves[CharmKind.Common] = Shelf("Common");
        _shelves[CharmKind.Relic] = Shelf("Relic");
        _icon = GetNode<TextureRect>("Page/Root/Info/Icon");
        _name = GetNode<Label>("Page/Root/Info/Name");
        _detail = GetNode<Label>("Page/Root/Info/Detail");
        _lore = GetNode<Label>("Page/Root/Info/Lore");
        _abilities = GetNode<Label>("Page/Root/Abilities/Scroll/Text");
        _pieces = GetNode<Label>("Page/Root/Pieces");
        _hint = GetNode<Label>("Page/Root/Hint");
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
            MoveFocus(Side.Top);
        else if (@event.IsActionPressed(InputSetup.MoveDown))
            MoveFocus(Side.Bottom);
        else if (@event.IsActionPressed(InputSetup.MoveLeft))
            MoveFocus(Side.Left);
        else if (@event.IsActionPressed(InputSetup.MoveRight))
            MoveFocus(Side.Right);
        else
            return;
        GetViewport().SetInputAsHandled();
    }

    private (Container, Container, Label) Shelf(string name) => (GetNode<Container>($"Page/Root/{name}/Slots"),
        GetNode<Container>($"Page/Root/{name}/Scroll/Items"), GetNode<Label>($"Page/Root/{name}/Count"));

    private void Fill()
    {
        var player = GetTree().GetFirstNodeInGroup(Groups.Player);
        _holder = player as ICharmHolder;
        foreach (var (_, button) in _cells)
            button.QueueFree();
        _cells.Clear();
        Describe(null, "아직 주운 장신구가 없다.");
        foreach (var charm in _holder?.Charms.Where(charm => charm.Owned) ?? Enumerable.Empty<Charm>())
            AddCell(charm);

        if (player is IAbilityHolder abilities)
            _abilities.Text = string.Join("\n", abilities.Abilities.Where(ability => ability.Found).Select(ability => ability.Unlocked
                ? $"{ability.DisplayName}: {KeyBindings.Fill(ability.Description)}"
                : KeyBindings.Fill($"{ability.DisplayName}: 구슬만 얻었다. {{skills}} 키로 해금한다.")));
        if (player is IHudSource { Inventory: { } goods })
            _pieces.Text = $"체력 조각 {Pieces(goods.HealthPieces, goods)}   호흡 조각 {Pieces(goods.BreathPieces, goods)}   조개 {goods.Shells}";
        _hint.Text = KeyBindings.Fill("우클릭 장착, 해제   {inventory} 닫기   {skills} 스킬");

        Refresh();
        if (_cells.Count > 0)
            _cells[0].Button.GrabFocus();
    }

    private static string Pieces(int count, IReadOnlyInventory goods) =>
        $"{count % goods.PiecesPerUpgrade}/{goods.PiecesPerUpgrade}";

    private void Describe(Charm charm, string message = "")
    {
        _icon.Texture = charm?.Icon;
        _name.Text = charm?.DisplayName ?? "";
        _detail.Text = charm?.Description ?? message;
        _lore.Text = charm?.Lore ?? "";
    }

    private void AddCell(Charm charm)
    {
        var button = NewCell(charm.Icon);
        button.FocusEntered += () => Describe(charm);
        button.MouseEntered += () => button.GrabFocus();
        button.GuiInput += input =>
        {
            if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } && !input.IsActionPressed("ui_accept"))
                return;
            button.AcceptEvent();
            Toggle(charm);
        };
        _shelves[charm.Kind].Items.AddChild(button);
        _cells.Add((charm, button));
    }

    private static Button NewCell(Texture2D icon)
    {
        var button = new Button
        {
            Icon = icon, IconAlignment = HorizontalAlignment.Center, CustomMinimumSize = Vector2.One * CellSize,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest, ThemeTypeVariation = EmptyCell,
        };
        button.AddThemeConstantOverride("icon_max_width", IconWidth);
        return button;
    }

    private void Toggle(Charm charm)
    {
        if (charm.Equipped)
            _holder.Unequip(charm);
        else if (!_holder.TryEquip(charm))
        {
            _detail.Text = "장착칸이 가득 찼다. 장착한 것을 먼저 우클릭해서 해제하자.";
            _lore.Text = "";
            return;
        }
        Describe(charm);
        Refresh();
    }

    private void Refresh()
    {
        foreach (var (charm, button) in _cells)
            button.ThemeTypeVariation = charm.Equipped ? EquippedCell : EmptyCell;
        foreach (var (kind, shelf) in _shelves)
        {
            var equipped = _holder?.Charms.Where(charm => charm.Equipped && charm.Kind == kind).ToList() ?? new List<Charm>();
            int slots = _holder?.SlotsFor(kind) ?? 0;
            shelf.Count.Text = $"{equipped.Count}/{slots}";
            foreach (var old in shelf.Slots.GetChildren())
                old.QueueFree();
            for (int i = 0; i < slots; i++)
            {
                var slot = NewCell(i < equipped.Count ? equipped[i].Icon : null);
                slot.ThemeTypeVariation = kind == CharmKind.Relic ? RelicCell : i < equipped.Count ? EquippedCell : EmptyCell;
                slot.MouseFilter = Control.MouseFilterEnum.Ignore;
                slot.FocusMode = Control.FocusModeEnum.None;
                shelf.Slots.AddChild(slot);
            }
        }
    }

    private void MoveFocus(Side side)
    {
        var now = _cells.FirstOrDefault(cell => cell.Button.HasFocus()).Button;
        if (now == null)
            _cells.FirstOrDefault().Button?.GrabFocus();
        else
            now.FindValidFocusNeighbor(side)?.GrabFocus();
    }
}
