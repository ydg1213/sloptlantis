using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 바다뱀의 몸. 기술들이 Steer로 머리를 몰면 몸통이 머리가 지나간 길을 따라온다. 노드 위치가 머리다.
/// 머리는 늘 앞으로만 나아가며 돌고, 속도와 도는 빠르기는 서서히 바뀐다. 떠밀릴 때(Push)는 몸 전체가 함께 밀린다.
/// 벽에는 부딪히지 않는다.
/// </summary>
public partial class SerpentBody : SwimmerBody
{
    /// <summary>등뼈 점 사이의 거리.</summary>
    private const float Step = 4f;

    [Export] public BossHurtbox HeadHurtbox { get; set; }
    [Export] public SerpentSkin Skin { get; set; }
    /// <summary>몸통의 맞는 자리들. 목에서 꼬리 순서로 놓는다.</summary>
    [Export] public Node2D Hurtboxes { get; set; }
    [Export] public float Length = 285f;
    [Export] public float WaveHeight = 6f;
    [Export] public float WaveSpeed = 5f;
    [Export] public float WaveLength = 190f;
    /// <summary>머리가 뒤집히는 빠르기.</summary>
    [Export] public float RollSpeed = 7f;
    /// <summary>머리가 지나온 길. Roll은 그때 머리가 구른 정도다.</summary>
    private readonly List<(Vector2 At, float Roll)> _trail = new();
    private BossHurtbox[] _parts = Array.Empty<BossHurtbox>();
    private PoseAnimator _animator;
    private float _time;
    private float _roll = -1f;
    private float _headSize = 1f;

    public override void _Ready()
    {
        _animator = new PoseAnimator(Head);
        _headSize = Head.Scale.X;
        _parts = Hurtboxes.GetChildren().OfType<BossHurtbox>().ToArray();
        foreach (var part in _parts.Append(HeadHurtbox))
            part.Struck += amount => EmitSignal(SignalName.Struck, amount);
        // 몸통은 머리를 따라 함께 옮겨지지 않고 지나온 길 위에 놓인다.
        Hurtboxes.TopLevel = true;
    }

    public override void SetPresent(bool present)
    {
        Visible = present;
        Skin.Visible = present;
        foreach (var part in _parts.Append(HeadHurtbox))
            part.SetExposed(present);
        SetPhysicsProcess(present);
    }

    /// <summary>머리를 그 자리에 놓고 몸을 뒤로 곧게 편다.</summary>
    public override void PlaceAt(Vector2 globalPosition, float heading)
    {
        GlobalPosition = globalPosition;
        Heading = heading;
        _roll = RollFor(heading);
        Push(Vector2.Zero);
        _trail.Clear();
        for (float back = 0f; back <= Length + Step * 4f; back += 3f)
            _trail.Add((globalPosition - Vector2.FromAngle(heading) * back, _roll));
        _animator.Reset();
        Arrange();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        _roll = Mathf.MoveToward(_roll, RollFor(Heading), RollSpeed * dt);
        GlobalPosition += Velocity * dt;
        for (int i = 0; Pushed && i < _trail.Count; i++)
            _trail[i] = (_trail[i].At + Velocity * dt, _trail[i].Roll);
        if (_trail.Count == 0 || _trail[0].At.DistanceTo(GlobalPosition) >= 3f)
            _trail.Insert(0, (GlobalPosition, _roll));
        int needed = (int)((Length + Step * 6f) / 3f) + 2;
        if (_trail.Count > needed)
            _trail.RemoveRange(needed, _trail.Count - needed);
        Arrange();
    }

    /// <summary>배가 아래로 오는 쪽. 거의 수직일 때는 지금 상태를 지켜 떨지 않게 한다.</summary>
    private float RollFor(float heading)
    {
        float across = Mathf.Cos(heading);
        return Mathf.Abs(across) < 0.25f ? Mathf.Sign(_roll) : Mathf.Sign(across);
    }

    private void Arrange()
    {
        _animator.Show(Pose);
        Head.GlobalRotation = 0f;
        // 구르는 순간에도 머리가 종잇장처럼 얇아지지 않게 한다.
        float across = Mathf.Max(Mathf.Abs(_roll), 0.45f) * (_roll < 0f ? -1f : 1f);
        Head.Scale = new Vector2(_headSize, _headSize * across);
        Head.GlobalRotation = Heading;
        Bite.Position = Vector2.FromAngle(Heading) * 10f;
        var tint = Tint(_time);
        Head.Modulate = tint;
        Skin.Modulate = Modulate * tint;

        var (spine, rolls) = Spine();
        Skin.Shape(spine, rolls, Step);
        for (int i = 0; i < _parts.Length; i++)
        {
            int at = Mathf.Min((int)((i + 1) * (Length - 40f) / _parts.Length / Step), spine.Length - 2);
            _parts[i].GlobalPosition = spine[at];
            _parts[i].GlobalRotation = (spine[at - 1] - spine[at + 1]).Angle();
        }
    }

    /// <summary>지나온 길 위에 같은 간격으로 점을 놓고, 모난 곳을 다듬은 뒤, 뒤로 갈수록 크게 물결치게 한다.</summary>
    private (Vector2[] Spine, float[] Rolls) Spine()
    {
        int count = (int)(Length / Step) + 1;
        var raw = new Vector2[count];
        var rolls = new float[count];
        float walked = 0f;
        int seg = 0;
        // 길의 첫 점은 최대 3px 뒤에 있으므로 머리 자리에서부터 잰다.
        (Vector2 At, float Roll) Point(int i) => i == 0 ? (GlobalPosition, _roll) : _trail[Mathf.Min(i - 1, _trail.Count - 1)];
        for (int i = 0; i < count; i++)
        {
            float wanted = i * Step;
            while (seg < _trail.Count - 1 && walked + Point(seg).At.DistanceTo(Point(seg + 1).At) < wanted)
            {
                walked += Point(seg).At.DistanceTo(Point(seg + 1).At);
                seg++;
            }
            var (from, to) = (Point(seg), Point(seg + 1));
            float gap = from.At.DistanceTo(to.At);
            float t = gap > 0.001f ? Mathf.Clamp((wanted - walked) / gap, 0f, 1f) : 0f;
            raw[i] = from.At.Lerp(to.At, t);
            rolls[i] = Mathf.Lerp(from.Roll, to.Roll, t);
        }

        var spine = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            int reach = Math.Min(3, Math.Min(i, count - 1 - i));
            var sum = Vector2.Zero;
            for (int k = -reach; k <= reach; k++)
                sum += raw[i + k];
            spine[i] = sum / (reach * 2 + 1);
        }
        for (int i = 1; i < count - 1; i++)
        {
            var side = (raw[i - 1] - raw[i + 1]).Normalized().Orthogonal();
            float back = i * Step;
            spine[i] += side * Mathf.Sin(_time * WaveSpeed - back * Mathf.Tau / WaveLength) * WaveHeight * Mathf.SmoothStep(20f, 150f, back);
        }
        return (spine, rolls);
    }
}
