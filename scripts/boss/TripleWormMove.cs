using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 세 구멍에서 한꺼번에 나와 차례로 문다. 진짜는 하나뿐이고 가짜는 한 대만 맞아도 거품이 되어 터진다.
/// 에코 소나를 쏘면 가짜가 비쳐 보인다.
/// </summary>
public partial class TripleWormMove : VentMove
{
    [Export] public VentWorm[] Decoys { get; set; } = System.Array.Empty<VentWorm>();
    [Export] public float SwayTime = 1.2f;
    [Export] public float LockTime = 0.6f;
    /// <summary>한 마리가 문 뒤 다음 마리가 겨누기까지의 시간.</summary>
    [Export] public float Gap = 0.35f;
    [Export] public float Speed = 560f;
    [Export] public float Range = 200f;
    [Export] public float Recovery = 1.3f;
    [Export] public float SeenThroughAlpha = 0.35f;

    private VentWorm[] _all = System.Array.Empty<VentWorm>();
    private readonly List<VentWorm> _order = new();
    private AimLine _line;
    private Vector2 _target;

    private float Turn => LockTime + Gap;

    public override void _Ready()
    {
        base._Ready();
        _all = Decoys.Append(Worm).ToArray();
        foreach (var decoy in Decoys)
        {
            decoy.Struck += _ => Pop(decoy);
            decoy.Heard += () => decoy.Modulate = new Color(0.6f, 0.95f, 1f, SeenThroughAlpha);
        }
    }

    protected override void BeginAttack()
    {
        // 어느 구멍이 진짜인지, 누가 먼저 물지를 섞는다.
        var vents = Shuffle(Vents);
        for (int i = 0; i < _all.Length; i++)
        {
            _all[i].Emerge(vents[i]);
            _all[i].Pose = "closed";
        }
        _order.Clear();
        _order.AddRange(Shuffle(_all));
    }

    protected override bool Attack(float delta)
    {
        for (int i = 0; i < _order.Count; i++)
            Perform(_order[i], Elapsed - SwayTime - i * Turn, SwayTime + i * Turn, i, delta);
        return Elapsed > SwayTime + _order.Count * Turn + Recovery;
    }

    /// <summary>t는 이 마리의 차례가 온 뒤 지난 시간이다.</summary>
    private void Perform(VentWorm worm, float t, float turnAt, int index, float delta)
    {
        if (!worm.IsOut)
            return;
        if (t < LockTime)
        {
            float sway = Mathf.Sin(Time * 3.2f + index * 2f) * 18f;
            worm.Reach(worm.Home.Mouth + new Vector2(sway, -44f), 130f, delta);
            if (t < 0f)
                return;
            if (PassedAttack(turnAt))
            {
                worm.Threatening = true;
                Warn();
                RemoveLine();
                _target = Inside(worm.HeadPosition + (Stage.PlayerPosition - worm.HeadPosition).LimitLength(Range));
                _line = Stage.Place(new AimLine(), worm.HeadPosition);
            }
            _line?.Aim(worm.HeadPosition, (_target - worm.HeadPosition).Normalized(), 1f, true);
            return;
        }
        if (PassedAttack(turnAt + LockTime))
        {
            RemoveLine();
            SoundStrike();
            worm.Threatening = false;
            worm.Pose = "open";
            worm.Bite.Live = true;
            worm.Aim = _target;
        }
        if (worm.Reach(worm.Aim, Speed, delta))
            worm.Bite.Live = false;
    }

    private void Pop(VentWorm decoy)
    {
        if (!decoy.IsOut)
            return;
        decoy.Vanish();
        Splash.Burst(decoy, Vector2.Up, 34, 130f, new Color(0.9f, 0.97f, 1f), 0f, -60f, 180f, decoy.HeadPosition);
    }

    private T[] Shuffle<T>(IEnumerable<T> items) => items.OrderBy(_ => Stage.Random.Randf()).ToArray();

    protected override void CleanUp()
    {
        RemoveLine();
        foreach (var decoy in Decoys)
            Pop(decoy);
        base.CleanUp();
    }

    private void RemoveLine()
    {
        if (IsInstanceValid(_line))
            _line.QueueFree();
        _line = null;
    }
}
