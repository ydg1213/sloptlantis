using Godot;

namespace Fisola;

/// <summary>퍼져 나가는 음파 그림. 다 퍼지면 스스로 사라진다.</summary>
public partial class EchoWave : Node2D
{
    public Color Color { get; set; } = Colors.White;

    private float _radius;
    private float _alpha = 1f;

    public void Expand(float radius, float duration)
    {
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            _radius = radius * t;
            _alpha = 1f - t;
            QueueRedraw();
        }), 0f, 1f, duration);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Draw()
    {
        for (int i = 0; i < 3; i++)
        {
            float r = _radius - i * 9f;
            if (r > 1f)
                DrawArc(Vector2.Zero, r, 0f, Mathf.Tau, 48, new Color(Color, _alpha * (1f - i * 0.3f)), 1.5f);
        }
    }
}
