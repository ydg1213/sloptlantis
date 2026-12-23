using Godot;

namespace Fisola;

/// <summary>
/// 앞쪽을 막는 방패. 앞에서 온 약한 공격은 막고, 뒤나 위에서 온 공격과 강공격은 그대로 받는다.
/// 막는 쪽에 방패를 그리고, 막아 내면 하얗게 번쩍인다.
/// </summary>
public partial class FrontGuard : Node2D, IDamageFilter
{
    [Export] public EnemyBrain Brain { get; set; }
    /// <summary>이 피해량부터는 막지 못한다.</summary>
    [Export] public int BreakDamage = 3;
    /// <summary>방패 그림. 오른쪽을 막는 모습으로 그려져 있다.</summary>
    [Export] public Texture2D Texture { get; set; }
    [Export] public float TextureScale = 0.25f;
    [Export] public float Distance = 13f;
    /// <summary>이보다 위에서 온 공격은 막지 못한다.</summary>
    [Export] public float OpenAbove = 18f;

    private float _flash;

    public int Filter(int amount, Vector2 sourcePosition)
    {
        // 방패가 아니라 몸을 기준으로 앞뒤를 가른다. 방패와 몸 사이에서 때려도 앞에서 온 공격이다.
        var offset = sourcePosition - GetParent<Node2D>().GlobalPosition;
        bool fromFront = offset.X * Brain.Facing > 0f && offset.Y > -OpenAbove;
        if (!fromFront || amount >= BreakDamage)
            return amount;
        _flash = 0.15f;
        return 0;
    }

    public override void _Process(double delta)
    {
        Position = new Vector2(Brain.Facing * Distance, 0f);
        Scale = new Vector2(Brain.Facing, 1f);
        _flash = Mathf.Max(0f, _flash - (float)delta);
        SelfModulate = _flash > 0f ? new Color(3f, 3f, 3f) : Colors.White;
    }

    public override void _Draw()
    {
        var size = Texture.GetSize() * TextureScale;
        DrawTextureRect(Texture, new Rect2(-size / 2f, size), false);
    }
}
