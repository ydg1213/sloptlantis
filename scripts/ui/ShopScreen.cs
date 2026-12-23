using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>상점 화면. 왼쪽에서 물건을 고르고 오른쪽에서 설명을 본다. 이미 산 물건은 다 팔렸다고 보인다.</summary>
public partial class ShopScreen : PausingScreen, IShopCounter
{
    [Export] public Color SoldColor = new(0.55f, 0.57f, 0.62f);

    private readonly List<(ShopItem Item, Charm Charm, Button Button)> _rows = new();
    private Container _list;
    private TextureRect _icon;
    private Label _name;
    private Label _detail;
    private Label _lore;
    private Label _shells;
    private Panel _keeperPanel;
    private TextureRect _portrait;
    private Label _comment;
    private Label _hint;
    private ShopTone _tone;
    private Node _player;

    public override void _Ready()
    {
        base._Ready();
        AddToGroup(Groups.ShopCounter);
        _list = GetNode<Container>("Page/Root/Goods/List");
        _icon = GetNode<TextureRect>("Page/Root/Info/Icon");
        _name = GetNode<Label>("Page/Root/Info/Name");
        _detail = GetNode<Label>("Page/Root/Info/Detail");
        _lore = GetNode<Label>("Page/Root/Info/Lore");
        _shells = GetNode<Label>("Page/Root/Shells");
        _keeperPanel = GetNode<Panel>("Page/Root/Keeper");
        _portrait = GetNode<TextureRect>("Page/Root/Keeper/Portrait");
        _comment = GetNode<Label>("Page/Root/Keeper/Comment");
        _hint = GetNode<Label>("Page/Root/Hint");
    }

    public void Open(IReadOnlyList<ShopItem> stock, ShopTone tone)
    {
        _player = GetTree().GetFirstNodeInGroup(Groups.Player);
        if (_player is not ICharmHolder holder || !TryOpen())
            return;
        _tone = tone;
        _keeperPanel.AddThemeStyleboxOverride("panel", tone.Skin.Panel);
        _portrait.Texture = tone.Skin.Portrait;
        _comment.AddThemeColorOverride("font_color", tone.Skin.TextColor);
        foreach (var (_, _, button) in _rows)
            button.QueueFree();
        _rows.Clear();
        foreach (var item in stock)
        {
            if (holder.Charms.FirstOrDefault(charm => charm.Name == item.CharmName) is { } charm)
                AddRow(item, charm);
        }
        _comment.Text = _rows.All(row => row.Charm.Owned) ? tone.SoldOut : tone.Browsing;
        _hint.Text = KeyBindings.Fill("{move_up}/{move_down} 고르기   {interact} 또는 클릭 사기   Esc 나가기");
        Refresh();
        if (_rows.Count > 0)
            _rows[0].Button.GrabFocus();
    }

    public override void _Input(InputEvent @event)
    {
        if (!Visible || @event.IsEcho())
            return;
        int now = _rows.FindIndex(row => row.Button.HasFocus());
        if (@event.IsActionPressed("ui_cancel") || @event.IsActionPressed(InputSetup.Inventory))
            Close();
        else if (@event.IsActionPressed(InputSetup.MoveUp))
            Focus(now - 1);
        else if (@event.IsActionPressed(InputSetup.MoveDown))
            Focus(now + 1);
        else if (@event.IsActionPressed(InputSetup.Interact) || @event.IsActionPressed("ui_accept"))
            Buy(now);
        else
            return;
        GetViewport().SetInputAsHandled();
    }

    private void AddRow(ShopItem item, Charm charm)
    {
        var button = new Button { Icon = charm.Icon, Alignment = HorizontalAlignment.Left, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        button.AddThemeConstantOverride("icon_max_width", 28);
        button.FocusEntered += () => ShowDetail(charm);
        button.MouseEntered += () => button.GrabFocus();
        button.Pressed += () => Buy(_rows.FindIndex(row => row.Button == button));
        _list.AddChild(button);
        _rows.Add((item, charm, button));
    }

    private void Focus(int index)
    {
        if (_rows.Count > 0)
            _rows[Mathf.PosMod(index, _rows.Count)].Button.GrabFocus();
    }

    private void Buy(int index)
    {
        if (index < 0 || _rows[index].Charm.Owned)
            return;
        var (item, charm, _) = _rows[index];
        if (_player is not IShopper shopper || _player is not ICollector collector || !shopper.TrySpendShells(item.Price))
        {
            _comment.Text = _tone.TooPoor;
            return;
        }
        collector.AddCharm(charm.Name);
        _comment.Text = _tone.Bought;
        Refresh();
    }

    private void ShowDetail(Charm charm)
    {
        _icon.Texture = charm.Icon;
        _name.Text = charm.DisplayName;
        _detail.Text = charm.Description;
        _lore.Text = charm.Lore;
    }

    private void Refresh()
    {
        foreach (var (item, charm, button) in _rows)
        {
            button.Text = charm.Owned ? $"{charm.DisplayName}   품절" : $"{charm.DisplayName}   조개 {item.Price}";
            button.Modulate = charm.Owned ? SoldColor : Colors.White;
        }
        if (_player is IHudSource { Inventory: { } goods })
            _shells.Text = $"가진 조개 {goods.Shells}";
    }
}
