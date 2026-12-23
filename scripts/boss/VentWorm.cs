using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 열수공에서 뻗어 나오는 관벌레 한 마리. 기술들이 Reach로 머리를 보내면 몸통이 구멍에서부터 휘어 따라온다.
/// 노드 위치는 쓰지 않고, 머리와 몸통을 전역 좌표에 놓는다.
/// </summary>
public partial class VentWorm : Node2D
{
    private const float Step = 4f;

    /// <summary>맞을 때마다 보낸다. 세기는 공격의 피해량이다.</summary>
    [Signal] public delegate void StruckEventHandler(int amount);
    /// <summary>에코 소나가 닿으면 보낸다.</summary>
    [Signal] public delegate void HeardEventHandler();

    [Export] public AnimatedSprite2D Head { get; set; }
    [Export] public SerpentSkin Skin { get; set; }
    [Export] public StrikeZone Bite { get; set; }
    [Export] public BossHurtbox HeadHurtbox { get; set; }
    [Export] public Node2D Hurtboxes { get; set; }
    [Export] public EchoSpot Ear { get; set; }
    [Export] public Color WarnColor = new(2.2f, 0.8f, 0.8f);

    public StringName Pose { get; set; } = "closed";
    public bool Threatening { get; set; }
    /// <summary>머리의 자리(전역 좌표).</summary>
    public Vector2 HeadPosition { get; private set; }
    /// <summary>지금 뻗어 나와 있는 구멍. 숨어 있으면 마지막으로 들어간 구멍이다.</summary>
    public Vent Home { get; private set; }
    public bool IsOut { get; private set; }
    /// <summary>머리를 이쪽으로 돌린다. 비워 두면 몸이 뻗은 쪽을 본다.</summary>
    public float? Gaze { get; set; }

    /// <summary>덮칠 자리. 기술이 정해 두고 쓴다.</summary>
    public Vector2 Aim { get; set; }

    private BossHurtbox[] _parts = System.Array.Empty<BossHurtbox>();
    private PoseAnimator _animator;
    private float _time;
    private float _facing = 1f;
    private float _heading = -Mathf.Pi / 2f;
    private float _size;

    public override void _Ready()
    {
        _animator = new PoseAnimator(Head);
        _size = Head.Scale.X;
        _parts = Hurtboxes.GetChildren().OfType<BossHurtbox>().Append(HeadHurtbox).ToArray();
        foreach (var part in _parts)
            part.Struck += amount => EmitSignal(SignalName.Struck, amount);
        Ear.Heard += () => EmitSignal(SignalName.Heard);
        foreach (var node in new Node2D[] { Head, Hurtboxes, Bite, HeadHurtbox, Ear })
            node.TopLevel = true;
        Show(false);
    }

    /// <summary>맞아도 페이즈의 체력이 줄지 않게 한다. 가짜에게 쓴다.</summary>
    public void SetFake(bool fake)
    {
        foreach (var part in _parts)
            part.Guarded = fake;
    }

    /// <summary>구멍 입구에서 나타난다.</summary>
    public void Emerge(Vent vent)
    {
        Home = vent;
        HeadPosition = vent.Mouth;
        Gaze = null;
        _heading = -Mathf.Pi / 2f;
        Modulate = Colors.White;
        _animator.Reset();
        Show(true);
        Arrange();
    }

    /// <summary>머리를 target 쪽으로 옮긴다. 닿았으면 true.</summary>
    public bool Reach(Vector2 target, float speed, float delta)
    {
        HeadPosition = HeadPosition.MoveToward(target, speed * delta);
        return HeadPosition.DistanceTo(target) < 2f;
    }

    /// <summary>구멍으로 들어간다. 다 들어갔으면 true.</summary>
    public bool Withdraw(float speed, float delta)
    {
        Relax();
        if (!IsOut || Reach(Home.Mouth, speed, delta))
        {
            Vanish();
            return true;
        }
        return false;
    }

    public void Vanish() => Show(false);

    public void Relax()
    {
        Threatening = false;
        Bite.Live = false;
        Pose = "closed";
        Gaze = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        if (IsOut)
            Arrange((float)delta);
    }

    private void Show(bool shown)
    {
        IsOut = shown;
        Visible = shown;
        Skin.Visible = shown;
        Head.Visible = shown;
        if (!shown)
            Bite.Live = false;
        foreach (var part in _parts)
            part.SetExposed(shown);
    }

    private void Arrange(float delta = 0f)
    {
        var spine = Spine();
        float along = (spine[0] - spine[Mathf.Min(5, spine.Length - 1)]).Angle();
        _heading = Mathf.LerpAngle(_heading, Gaze ?? along, delta == 0f ? 1f : 1f - Mathf.Exp(-14f * delta));
        if (Mathf.Abs(Mathf.Cos(_heading)) > 0.2f)
            _facing = Mathf.Sign(Mathf.Cos(_heading));

        _animator.Show(Pose);
        var tint = Threatening && Mathf.PosMod(_time, 0.14f) < 0.07f ? WarnColor : Colors.White;
        Head.GlobalPosition = HeadPosition;
        Head.GlobalRotation = _heading;
        Head.Scale = new Vector2(_size, _size * _facing);
        Head.Modulate = Modulate * tint;
        Skin.Modulate = Modulate * tint;

        var rolls = new float[spine.Length];
        System.Array.Fill(rolls, _facing);
        Skin.Shape(spine, rolls, Step);

        HeadHurtbox.GlobalPosition = HeadPosition;
        HeadHurtbox.GlobalRotation = _heading;
        Bite.GlobalPosition = HeadPosition + Vector2.FromAngle(_heading) * 8f;
        Ear.GlobalPosition = HeadPosition;
        int count = _parts.Length - 1;
        for (int i = 0; i < count; i++)
        {
            int at = Mathf.Min((i + 1) * spine.Length / (count + 1), spine.Length - 2);
            _parts[i].GlobalPosition = spine[at];
            _parts[i].GlobalRotation = (spine[at] - spine[at + 1]).Angle();
        }
    }

    /// <summary>머리에서 구멍 속까지 휘어진 곡선. 구멍에서는 곧게 위로 나온다.</summary>
    private Vector2[] Spine()
    {
        var root = Home.Mouth + new Vector2(0f, 22f);
        float rise = Mathf.Max(24f, (root.Y - HeadPosition.Y) * 0.7f);
        float sway = Mathf.Sin(_time * 2.4f) * 7f;
        var bend = root + new Vector2(sway, -rise);
        float length = Mathf.Max(HeadPosition.DistanceTo(bend) + bend.DistanceTo(root) * 0.9f, 20f);
        int count = Mathf.Max(6, Mathf.RoundToInt(length / Step));
        var spine = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (count - 1f);
            spine[i] = HeadPosition.Lerp(bend, t).Lerp(bend.Lerp(root, t), t);
        }
        return spine;
    }
}
