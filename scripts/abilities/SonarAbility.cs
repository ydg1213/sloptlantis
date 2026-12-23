using System;
using Godot;

namespace Fisola;

/// <summary>
/// 에코 소나. 음파가 원을 그리며 퍼지고, 닿은 IEchoRevealable(숨은 통로 등)이 드러난다.
/// </summary>
public partial class SonarAbility : Ability
{
    [Export] public Node2D Origin { get; set; }
    [Export] public float Radius = 170f;
    [Export] public float WaveTime = 0.6f;
    [Export] public float Cooldown = 1f;
    [Export] public Color WaveColor = new(0.65f, 0.95f, 1f);

    /// <summary>스킬이 올리는 연사 비율.</summary>
    public float FireRate { get; set; }
    /// <summary>음파를 쏠 때마다 중심과 반지름을 알린다.</summary>
    public event Action<Vector2, float> Pinged;

    private float _cooldown;

    public override void _PhysicsProcess(double delta)
    {
        _cooldown = Mathf.Max(0f, _cooldown - (float)delta);
        if (Unlocked && _cooldown <= 0f && Origin != null && Input.IsActionJustPressed(InputSetup.Sonar))
            Ping();
    }

    private void Ping()
    {
        _cooldown = Cooldown / (1f + FireRate);
        var center = Origin.GlobalPosition;

        var wave = new EchoWave { Color = WaveColor, ZIndex = 8 };
        Origin.GetParent().AddChild(wave);
        wave.GlobalPosition = center;
        wave.Expand(Radius, WaveTime);

        Pinged?.Invoke(center, Radius);
        foreach (var node in GetTree().GetNodesInGroup(Groups.EchoRevealable))
        {
            if (node is IEchoRevealable hidden && DistanceTo(hidden.EchoBounds, center) <= Radius)
                hidden.Reveal();
        }
    }

    private static float DistanceTo(Rect2 rect, Vector2 point) =>
        point.DistanceTo(point.Clamp(rect.Position, rect.End));
}
