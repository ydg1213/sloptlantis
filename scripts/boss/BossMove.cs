using System;
using Godot;

namespace Fisola;

/// <summary>
/// 보스의 기술 하나. 새 기술은 이 클래스를 상속하고 페이즈의 Moves 아래에 붙이면 된다.
/// Step이 매 프레임 불리며, 끝나면 true를 돌려준다.
/// </summary>
public abstract partial class BossMove : Node
{
    /// <summary>격노한 뒤에만 쓰는 기술인지.</summary>
    [Export] public bool EnragedOnly;
    /// <summary>격노하기 전에만 쓰는 기술인지.</summary>
    [Export] public bool CalmOnly;
    /// <summary>다른 기술을 이만큼 쓰는 동안 한 번도 안 나왔으면 다음에는 꼭 쓴다. 0이면 정하지 않는다.</summary>
    [Export] public int MaxGap;

    [ExportGroup("소리")]
    /// <summary>공격을 예고하는 순간 나는 소리. 기술마다 달라서 귀로도 구별할 수 있다.</summary>
    [Export] public SoundEffect WarnSound { get; set; }
    /// <summary>공격이 나가는 순간 나는 소리.</summary>
    [Export] public SoundEffect StrikeSound { get; set; }

    /// <summary>공격을 예고할 때마다 알린다.</summary>
    public event Action Warned;

    protected BossStage Stage { get; private set; }
    /// <summary>격노한 상태에서 시작했는지. 더 센 모습으로 바꿀 때 본다.</summary>
    protected bool Enraged { get; private set; }
    /// <summary>기술을 시작한 뒤 지난 시간(초).</summary>
    protected float Time { get; private set; }

    private float _before;

    public void Begin(BossStage stage, bool enraged = false)
    {
        Stage = stage;
        Enraged = enraged;
        Time = 0f;
        _before = -1f;
        OnBegin();
    }

    public bool Tick(float delta)
    {
        bool done = Step(delta);
        _before = Time;
        Time += delta;
        return done;
    }

    /// <summary>도중에 그만둘 때 남은 것을 치운다.</summary>
    public virtual void Cancel() { }

    protected virtual void OnBegin() { }

    protected abstract bool Step(float delta);

    /// <summary>이제 공격이 온다는 것을 소리로 알린다. 몸짓이 바뀌는 순간에 부른다.</summary>
    protected void Warn()
    {
        Stage.Sound(WarnSound);
        Warned?.Invoke();
    }

    /// <summary>공격이 나가는 소리를 낸다.</summary>
    protected void SoundStrike() => Stage.Sound(StrikeSound);

    /// <summary>그 시각을 이번 프레임에 막 지났는지. 한 번만 할 일에 쓴다.</summary>
    protected bool Passed(float moment) => _before < moment && Time >= moment;
}
