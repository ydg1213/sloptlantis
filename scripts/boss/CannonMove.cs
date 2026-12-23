using Godot;

namespace Fisola;

/// <summary>등에 진 배의 대포를 플레이어 쪽으로 부채꼴로 쏜다. 탄 사이로 헤엄쳐 빠져나간다.</summary>
public partial class CannonMove : VolleyMove
{
    [Export] public int Shots = 3;
    [Export] public int EnragedShots = 4;
    [Export] public float SpreadDegrees = 24f;
    [Export] public float Speed = 150f;

    protected override void Fire(int salvo)
    {
        var from = MuzzlePosition;
        float aim = (Stage.PlayerPosition - from).Angle();
        int count = Enraged ? EnragedShots : Shots;
        for (int i = 0; i < count; i++)
        {
            // 차례마다 반 칸씩 엇갈려, 같은 자리에 가만히 있으면 다음 차례에 맞는다.
            float turn = Mathf.DegToRad((i - (count - 1) / 2f + salvo % 2 * 0.5f) * SpreadDegrees);
            var way = Vector2.FromAngle(aim + turn);
            Stage.Place(new Cannonball { Velocity = way * Speed }, from + way * 14f);
        }
        Stage.Shake(3f, 0.2f);
        Splash.Burst(Fighter, Vector2.FromAngle(aim), 20, 110f, new Color(0.85f, 0.95f, 1f, 0.8f), 0f, -50f, 60f, from);
    }
}
