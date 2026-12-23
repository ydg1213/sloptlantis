using Godot;

namespace Fisola;

/// <summary>어깨로 돌진할 때 몸 앞에서 활처럼 휘어 갈라지는 바람.</summary>
public partial class RamWave : Node2D
{
    [Export] public BossFighter Fighter { get; set; }
    /// <summary>몸 가운데에서 본 바람의 맨 앞. X는 앞쪽이다.</summary>
    [Export] public Vector2 Tip = new(38f, -4f);
    [Export] public float HalfHeight = 26f;
    [Export] public Color Color = new(0.55f, 0.9f, 1f);

    public bool Blowing { get; set; }

    private float _strength;
    private float _time;

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        float before = _strength;
        _strength = Mathf.MoveToward(_strength, Blowing ? 1f : 0f, (float)delta * 8f);
        if (_strength > 0f || before > 0f)
            QueueRedraw();
    }

    public override void _Draw()
    {
        if (_strength <= 0f)
            return;
        // 두 겹의 활이 번갈아 떨리며 뒤로 흩날린다.
        for (int layer = 0; layer < 2; layer++)
        {
            float half = HalfHeight * (1f - layer * 0.28f) * _strength;
            float back = layer * 8f + (Mathf.PosMod(_time * 24f + layer, 2f) < 1f ? 1f : 0f);
            for (float y = -half; y <= half; y += 1f)
            {
                float edge = Mathf.Abs(y) / half;
                float x = Tip.X - back - edge * edge * 22f;
                float thick = Mathf.Max(1f, Mathf.Round(4f * (1f - edge)));
                if (edge > 0.6f && Mathf.PosMod(y + _time * 60f, 4f) < 1.5f)
                    continue;
                var color = layer == 0 ? Color.Lerp(Colors.White, 1f - edge) : Color;
                DrawRect(new Rect2(Fighter.Facing > 0f ? x : -x - thick, Tip.Y + y, thick, 1f), new Color(color, (0.9f - layer * 0.35f) * (1f - edge * 0.5f)));
            }
        }
    }
}
