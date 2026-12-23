using Godot;

namespace Fisola;

/// <summary>눈가루가 도는 낮은 회오리. 노드 위치가 바닥이고, 정해진 거리를 가면 흩어진다.</summary>
public partial class Whirlwind : Node2D, IResettable
{
    public float Speed { get; set; } = 150f;
    public Vector2 Size { get; set; } = new(26f, 34f);
    public float Range { get; set; } = 420f;
    public int Damage { get; set; } = 1;

    private StrikeZone _zone;
    private float _travelled;
    private float _time;

    public override void _Ready()
    {
        ZIndex = 4;
        AddToGroup(Groups.Resettable);
        _zone = new StrikeZone { Size = Size - new Vector2(8f, 4f), Damage = Damage, Live = true, Position = new Vector2(0f, -Size.Y / 2f) };
        AddChild(_zone);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        Position += new Vector2(Speed * (float)delta, 0f);
        _travelled += Mathf.Abs(Speed) * (float)delta;
        float left = Mathf.Clamp((Range - _travelled) / 50f, 0f, 1f);
        Modulate = new Color(1f, 1f, 1f, left);
        _zone.Live = left > 0.5f;
        QueueRedraw();
        if (left <= 0f)
            QueueFree();
    }

    public void ResetState() => QueueFree();

    public override void _Draw()
    {
        // 위로 갈수록 넓어지는 고리들이 엇갈려 돈다.
        for (float y = 0f; y < Size.Y; y += 3f)
        {
            float up = y / Size.Y;
            float half = Mathf.Lerp(4f, Size.X / 2f + 3f, up);
            float lean = Mathf.Sin(_time * 7f - up * 4f) * 3f;
            float turn = _time * 16f + y * 0.7f;
            DrawRect(new Rect2(lean - half, -y - 3f, half * 2f, 3f), new Color(0.45f, 0.66f, 0.95f, 0.5f));
            for (int i = 0; i < 2; i++)
            {
                float x = Mathf.Round((lean + Mathf.Sin(turn + i * Mathf.Pi) * half) / 2f) * 2f;
                DrawRect(new Rect2(x - 3f, -y - 3f, 6f, 2f), Colors.White);
            }
        }
        for (int i = 0; i < 10; i++)
        {
            float at = _time * 5f + i * 2.4f;
            float up = Mathf.PosMod(i * 0.31f + _time * 0.8f, 1f);
            DrawRect(new Rect2((new Vector2(Mathf.Sin(at) * Size.X * 0.8f, -up * (Size.Y + 8f))).Round(), Vector2.One * 2f), new Color(0.9f, 0.98f, 1f, 1f - up));
        }
    }
}
