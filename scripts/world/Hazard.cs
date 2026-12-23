using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>
/// 가시 같은 피해 지형. 노드 위치가 왼쪽 위 모서리다.
/// IHazardTarget을 구현한 대상(플레이어)에게만 피해를 주며, 적은 맞지 않는다.
/// Facing으로 천장이나 벽에 붙일 수 있다. Size는 돌리지 않은 실제 영역 크기다.
/// 올라서 있는 동안 계속 피해를 주지만, 대상이 무적인 동안은 들어가지 않는다.
/// </summary>
[Tool]
public partial class Hazard : Area2D
{
    /// <summary>가시 끝이 향하는 쪽. Up은 바닥, Down은 천장, Left와 Right는 벽에 붙은 가시다.</summary>
    public enum SpikeFacing { Up, Down, Left, Right }

    private SpikeFacing _facing = SpikeFacing.Up;
    private Vector2 _size = new(32f, 10f);
    private CollisionShape2D _shapeNode;
    private readonly List<IHazardTarget> _targets = new();

    [Export]
    public Vector2 Size
    {
        get => _size;
        set
        {
            _size = value;
            RectCollision.Resize(_shapeNode, value);
            QueueRedraw();
        }
    }

    [Export]
    public SpikeFacing Facing
    {
        get => _facing;
        set
        {
            _facing = value;
            QueueRedraw();
        }
    }

    /// <summary>반 칸 단위 피해량. 1이면 하트 반 칸.</summary>
    [Export] public int Damage = 1;
    [Export] public Color SpikeColor = new(0.9f, 0.25f, 0.3f);
    /// <summary>가시 그림. 비우면 임시 삼각형으로 그린다.</summary>
    [Export] public Texture2D Texture;
    /// <summary>그림 한 장이 차지하는 가로 길이. 바닥에 맞춰 옆으로 이어 그린다.</summary>
    [Export] public float TextureWidth = 32f;

    /// <summary>그림 밑동을 땅속으로 밀어 넣는 깊이. 바닥은 풀이 들쭉날쭉해서 더 깊이 넣는다.</summary>
    [Export] public float FloorSink = 6f;
    [Export] public float WallSink = 2f;

    public override void _Ready()
    {
        // 땅 그림이 밑동을 가리도록 땅보다 먼저 그린다.
        ZIndex = -1;
        _shapeNode = RectCollision.Attach(this, _size);

        if (Engine.IsEditorHint())
            return;

        CollisionMask = PhysicsLayers.Player;
        BodyEntered += body =>
        {
            if (body is IHazardTarget target && !_targets.Contains(target))
                _targets.Add(target);
        };
        BodyExited += body =>
        {
            if (body is IHazardTarget target)
                _targets.Remove(target);
        };
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Engine.IsEditorHint() || _targets.Count == 0)
            return;

        // 부활로 순간 이동한 직후에는 영역 이탈 신호가 한 프레임 늦으므로 실제로 겹치는지 다시 확인한다.
        var area = new Rect2(GlobalPosition, _size);
        foreach (var target in _targets)
        {
            if (area.Intersects(target.Bounds))
                target.TakeDamage(Damage, area.GetCenter());
        }
    }

    public override void _Draw()
    {
        // 아래에서는 늘 바닥 가시로 그리고, 좌표계를 돌려서 벽과 천장에 붙인다.
        bool onWall = _facing is SpikeFacing.Left or SpikeFacing.Right;
        var drawn = onWall ? new Vector2(_size.Y, _size.X) : _size;
        float angle = _facing switch
        {
            SpikeFacing.Down => Mathf.Pi,
            SpikeFacing.Left => -Mathf.Pi / 2f,
            SpikeFacing.Right => Mathf.Pi / 2f,
            _ => 0f,
        };
        DrawSetTransform(_size / 2f - (drawn / 2f).Rotated(angle), angle);

        if (Texture != null)
        {
            DrawTextured(drawn);
            return;
        }

        const float spikeWidth = 8f;
        int count = Mathf.Max(1, Mathf.FloorToInt(drawn.X / spikeWidth));
        float w = drawn.X / count;
        for (int i = 0; i < count; i++)
        {
            var points = new[]
            {
                new Vector2(i * w, drawn.Y),
                new Vector2(i * w + w / 2f, 0f),
                new Vector2((i + 1) * w, drawn.Y),
            };
            DrawColoredPolygon(points, SpikeColor);
        }
    }

    private void DrawTextured(Vector2 size)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(size.X / TextureWidth));
        float w = size.X / count;
        float h = w * Texture.GetHeight() / Texture.GetWidth();
        float sink = _facing == SpikeFacing.Up ? FloorSink : WallSink;
        for (int i = 0; i < count; i++)
            DrawTextureRect(Texture, new Rect2(i * w, size.Y - h + sink, w, h), false);
    }
}
