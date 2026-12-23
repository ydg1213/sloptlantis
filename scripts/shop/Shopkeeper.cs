using System;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>마을의 상점 주인. 플레이어가 멀리 가 볼수록 새 물건을 들여놓고 말투가 바뀐다. 사고파는 일은 상점 화면이 맡는다.</summary>
public partial class Shopkeeper : Npc
{
    /// <summary>구역 번호 순서대로. 0번은 아직 마을을 떠나기 전이다.</summary>
    [Export] public ShopTone[] Tones { get; set; } = Array.Empty<ShopTone>();
    [Export] public ShopItem[] Stock { get; set; } = Array.Empty<ShopItem>();

    protected override void Talk()
    {
        int stage = Mathf.Clamp(Journey.Farthest, 0, Tones.Length - 1);
        var tone = Tones[stage];
        string heard = $"{Owner?.Name}/ShopTone{stage}";
        var lines = GameSession.HasFlag(heard) ? new[] { tone.Again } : tone.Greeting;
        GameSession.Raise(heard);
        Say(lines, tone.Skin.Speaker, () => OpenCounter(tone));
    }

    private void OpenCounter(ShopTone tone)
    {
        var stock = Stock.Where(item => item.FromZone <= Journey.Farthest).ToList();
        if (stock.Count > 0)
            (GetTree().GetFirstNodeInGroup(Groups.ShopCounter) as IShopCounter)?.Open(stock, tone);
    }
}
