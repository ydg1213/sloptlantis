using System;
using Godot;

namespace Fisola;

/// <summary>보스전이 벌어지는 자리. 기술들이 바닥과 벽의 위치, 플레이어, 탄을 놓을 곳을 여기서 얻는다.</summary>
public sealed class BossStage
{
    public BossStage(Node2D owner, Rect2 arena)
    {
        Owner = owner;
        Arena = arena;
    }

    /// <summary>탄이나 장판을 붙일 노드. 자리는 전역 좌표로 정한다.</summary>
    public Node2D Owner { get; }
    /// <summary>싸움터의 전역 범위. 아래 변이 바닥이다.</summary>
    public Rect2 Arena { get; }
    public float Floor => Arena.End.Y;
    public RandomNumberGenerator Random { get; } = new();

    public Vector2 PlayerPosition =>
        Owner.GetTree().GetFirstNodeInGroup(Groups.Player) is Node2D player ? player.GlobalPosition : Arena.GetCenter();

    /// <summary>벽에서 margin만큼 떨어진 안쪽으로 맞춘 X.</summary>
    public float ClampX(float x, float margin) => Mathf.Clamp(x, Arena.Position.X + margin, Arena.End.X - margin);

    /// <summary>화면을 흔든다. 무거운 것이 부딪힐 때 쓴다.</summary>
    public void Shake(float strength, float time)
    {
        if (strength > 0f)
            (Owner.GetViewport().GetCamera2D() as ZoneCamera)?.Shake(strength, time);
    }

    public void Sound(SoundEffect sound) => SoundBoard.Of(Owner)?.Play(sound);

    /// <summary>바닥에서 이는 먼지. way는 날리는 쪽(-1, 0, 1)이다.</summary>
    public void Dust(float x, float way, int amount, float speed) =>
        Splash.Burst(Owner, new Vector2(way, -0.55f), amount, speed, new Color(0.78f, 0.72f, 0.86f, 0.85f), 0f, 150f, way == 0f ? 80f : 32f, new Vector2(x, Floor - 2f));

    public T Place<T>(T node, Vector2 globalPosition) where T : Node2D
    {
        node.Position = Owner.ToLocal(globalPosition);
        Owner.AddChild(node);
        return node;
    }

    public void Shoot(Vector2 from, Vector2 velocity, Color color, float radius = 4f, float gravity = 0f) => Place(new EnemyShot
    {
        Velocity = velocity,
        Color = color,
        Radius = radius,
        Gravity = gravity,
    }, from);
}
