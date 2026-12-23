using Godot;

namespace Fisola;

/// <summary>
/// 호흡 게이지만 맡는다. 잠겨 있고 공기 공급원이 없으면 줄고, 그 밖에는 즉시 가득 찬다.
/// 0이 되면 Depleted 신호를 한 번 보낸다. 무엇이 잠겼다고 판단할지는 주인이 정해 Tick에 넘긴다.
/// </summary>
public partial class BreathComponent : Node, IBreather, IReadOnlyBreath
{
    [Signal] public delegate void DepletedEventHandler();

    /// <summary>잠긴 채 버틸 수 있는 시간(초).</summary>
    [Export] public float MaxBreath = 30f;

    public float Current { get; private set; }
    public float Max => MaxBreath;
    public float Ratio => MaxBreath > 0f ? Current / MaxBreath : 1f;

    private int _airSources;
    private bool _depletedSent;

    public override void _Ready() => Reset();

    public void AddAirSource() => _airSources++;

    public void RemoveAirSource() => _airSources = Mathf.Max(0, _airSources - 1);

    public void Tick(float delta, bool submerged)
    {
        if (!submerged || _airSources > 0)
        {
            Current = MaxBreath;
            _depletedSent = false;
            return;
        }

        Current = Mathf.Max(0f, Current - delta);
        if (Current <= 0f && !_depletedSent)
        {
            _depletedSent = true;
            EmitSignal(SignalName.Depleted);
        }
    }

    /// <summary>숨을 조금 되찾는다. 이미 다 떨어졌으면 소용없다.</summary>
    public void Refill(float seconds)
    {
        if (Current > 0f)
            Current = Mathf.Min(MaxBreath, Current + seconds);
    }

    /// <summary>참을 수 있는 시간을 조금 바꾼다.</summary>
    public void ChangeMax(float seconds)
    {
        MaxBreath += seconds;
        Current = Mathf.Min(Current + Mathf.Max(0f, seconds), MaxBreath);
    }

    public void Reset()
    {
        Current = MaxBreath;
        _depletedSent = false;
    }
}
