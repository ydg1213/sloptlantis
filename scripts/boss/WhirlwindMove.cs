using Godot;

namespace Fisola;

/// <summary>부채를 부쳐 바닥을 따라 흘러가는 회오리를 보낸다. 더블 점프로 넘는다.</summary>
public partial class WhirlwindMove : VolleyMove
{
    [Export] public float Speed = 150f;
    [Export] public float EnragedSpeed = 175f;
    [Export] public Vector2 Size = new(26f, 34f);

    protected override void Fire(int salvo)
    {
        Stage.Place(new Whirlwind { Speed = Fighter.Facing * (Enraged ? EnragedSpeed : Speed), Size = Size },
            new Vector2(Fighter.GlobalPosition.X + Fighter.Facing * 8f, Stage.Floor));
        Splash.Burst(Fighter, new Vector2(Fighter.Facing, -0.2f), 18, 150f, new Color(0.85f, 0.96f, 1f), 0f, 0f, 40f, MuzzlePosition);
    }
}
