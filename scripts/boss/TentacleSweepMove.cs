using Godot;

namespace Fisola;

/// <summary>한쪽 벽에서 바닥을 훑는 촉수를 뻗고, 이어서 반대쪽에서도 뻗는다. 뛰어넘거나 끝까지 물러난다.</summary>
public partial class TentacleSweepMove : BossMove
{
    [Export] public Texture2D Texture { get; set; }
    [Export] public float Reach = 350f;
    [Export] public float Thickness = 22f;
    [Export] public float Interval = 1.25f;
    [Export] public float WarnTime = 0.85f;
    [Export] public float Recovery = 1.3f;

    private float _side;

    protected override void OnBegin() => _side = Stage.Random.Randf() < 0.5f ? 1f : -1f;

    protected override bool Step(float delta)
    {
        if (Passed(0f))
            Stretch(_side);
        if (Passed(Interval))
            Stretch(-_side);
        return Time > Interval + Recovery;
    }

    /// <summary>side가 1이면 왼쪽 벽에서 오른쪽으로, -1이면 그 반대로 뻗는다.</summary>
    private void Stretch(float side)
    {
        Warn();
        float wall = side > 0f ? Stage.Arena.Position.X : Stage.Arena.End.X;
        Stage.Place(new Tentacle
        {
            Texture = Texture,
            Reach = Reach,
            Thickness = Thickness,
            WarnTime = WarnTime,
            Stretched = SoundStrike,
            HoldTime = 0.22f,
            Rotation = -side * Mathf.Pi / 2f,
        }, new Vector2(wall, Stage.Floor - Thickness / 2f));
    }
}
