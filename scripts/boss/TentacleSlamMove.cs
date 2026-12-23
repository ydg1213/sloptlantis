using Godot;

namespace Fisola;

/// <summary>플레이어가 있던 자리로 촉수를 위에서 차례로 내리꽂는다. 계속 움직여서 피한다.</summary>
public partial class TentacleSlamMove : BossMove
{
    [Export] public Texture2D Texture { get; set; }
    [Export] public int Count = 4;
    [Export] public float Interval = 0.62f;
    /// <summary>닿을 자리가 보인 뒤 내리꽂히기까지의 시간.</summary>
    [Export] public float WarnTime = 0.75f;
    [Export] public float Recovery = 1.4f;

    protected override bool Step(float delta)
    {
        for (int i = 0; i < Count; i++)
        {
            if (Passed(i * Interval))
                Slam();
        }
        return Time > (Count - 1) * Interval + Recovery;
    }

    private void Slam()
    {
        Warn();
        Stage.Place(new Tentacle { Texture = Texture, Reach = Stage.Arena.Size.Y, WarnTime = WarnTime, Stretched = SoundStrike },
            new Vector2(Stage.ClampX(Stage.PlayerPosition.X, 16f), Stage.Arena.Position.Y));
    }
}
