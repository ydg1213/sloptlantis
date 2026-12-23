using Godot;

namespace Fisola;

/// <summary>등의 분화구에서 불똥을 높이 뿜는다. 하나는 플레이어 자리로, 나머지는 양옆으로 떨어진다.</summary>
public partial class EmberMove : VolleyMove
{
    [Export] public int Embers = 3;
    [Export] public int EnragedEmbers = 5;
    /// <summary>떨어지는 자리 사이의 거리. 피솔라가 사이에 설 수 있어야 한다.</summary>
    [Export] public float Spacing = 62f;
    [Export] public float FlightTime = 0.95f;
    [Export] public float Pull = 620f;
    [Export] public Color Color = new(1f, 0.6f, 0.2f);

    protected override void Fire(int salvo)
    {
        var from = MuzzlePosition;
        var player = Stage.PlayerPosition;
        int count = Enraged ? EnragedEmbers : Embers;
        for (int i = 0; i < count; i++)
        {
            float x = player.X + (i - (count - 1) / 2f) * Spacing;
            var way = new Vector2(x, Stage.Floor - 8f) - from;
            Stage.Place(new Ember
            {
                Color = Color, Gravity = Pull,
                Velocity = new Vector2(way.X / FlightTime, way.Y / FlightTime - Pull * FlightTime / 2f),
            }, from);
        }
        Stage.Shake(3f, 0.25f);
        Splash.Burst(Fighter, Vector2.Up, 24, 190f, Color, 0f, 300f, 60f, from);
    }
}
