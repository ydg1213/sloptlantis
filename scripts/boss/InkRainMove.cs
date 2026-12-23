using Godot;

namespace Fisola;

/// <summary>위에서 먹물 방울을 줄지어 떨어뜨린다. 줄마다 한 방울은 플레이어가 서 있는 곳을 노리고, 그 옆 한쪽이 비어 있다.</summary>
public partial class InkRainMove : BossMove
{
    [Export] public int Waves = 3;
    [Export] public float Interval = 0.95f;
    [Export] public float Spacing = 40f;
    /// <summary>비워 두는 틈의 반 너비.</summary>
    [Export] public float HalfGap = 46f;
    /// <summary>플레이어와 틈 가운데 사이의 거리.</summary>
    [Export] public float GapDistance = 72f;
    [Export] public float Speed = 120f;
    [Export] public float Recovery = 1.2f;
    [Export] public Color ShotColor = new(0.45f, 0.3f, 0.85f);

    protected override bool Step(float delta)
    {
        for (int wave = 0; wave < Waves; wave++)
        {
            if (Passed(wave * Interval))
                Drop();
        }
        return Time > (Waves - 1) * Interval + Recovery;
    }

    private void Drop()
    {
        Warn();
        // 가만히 있으면 맞고, 틈 쪽으로 움직이면 피할 수 있다. 벽에 붙어 있으면 틈은 늘 안쪽에 난다.
        float target = Stage.ClampX(Stage.PlayerPosition.X, 8f);
        float side = Stage.Random.Randf() < 0.5f ? -1f : 1f;
        if (!Mathf.IsEqualApprox(Stage.ClampX(target + side * GapDistance, HalfGap), target + side * GapDistance))
            side = -side;
        float gap = target + side * GapDistance;
        float left = Stage.Arena.Position.X + 8f;
        for (float x = left + Mathf.PosMod(target - left, Spacing); x < Stage.Arena.End.X - 7f; x += Spacing)
        {
            if (Mathf.Abs(x - gap) > HalfGap)
                Stage.Shoot(new Vector2(x, Stage.Arena.Position.Y + 10f), new Vector2(0f, Speed), ShotColor, 5f);
        }
    }
}
