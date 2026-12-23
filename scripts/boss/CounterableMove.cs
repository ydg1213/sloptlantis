using Godot;

namespace Fisola;

/// <summary>
/// 받아칠 수 있는 기술. 정해진 방법으로 받아치면(Break) 기술이 깨지고, 보스가 한동안 무방비가 된다.
/// 받아치지 않아도 이길 수 있어야 하므로 깨지지 않은 기술도 스스로 끝난다.
/// </summary>
public abstract partial class CounterableMove : BossMove
{
    [ExportGroup("받아치기")]
    /// <summary>받아친 뒤 무방비로 있는 시간(초).</summary>
    [Export] public float BrokenTime = 3f;
    /// <summary>받아쳤을 때 나는 소리.</summary>
    [Export] public SoundEffect BrokenSound { get; set; }

    /// <summary>기술을 쓰고 있는지. 보스가 쉬는 동안 온 신호를 걸러 낼 때 본다.</summary>
    protected bool Running { get; private set; }
    protected bool Broken { get; private set; }

    private float _brokenAt;

    protected sealed override void OnBegin()
    {
        Running = true;
        Broken = false;
        Prepare();
    }

    protected sealed override bool Step(float delta)
    {
        bool done;
        if (Broken)
        {
            Reel(delta);
            done = Time >= _brokenAt + BrokenTime;
        }
        else
            done = Act(delta);
        if (done)
            Finish();
        return done;
    }

    public sealed override void Cancel()
    {
        if (Running)
            Finish();
    }

    /// <summary>기술을 깨뜨린다. 쓰는 중이 아니거나 이미 깨졌으면 아무 일도 없다.</summary>
    protected void Break()
    {
        if (!Running || Broken)
            return;
        Broken = true;
        _brokenAt = Time;
        Stage.Sound(BrokenSound);
        OnBroken();
    }

    protected abstract void Prepare();
    protected abstract bool Act(float delta);
    protected abstract void OnBroken();
    /// <summary>깨진 채로 있는 동안 하는 일(미끄러지기 등).</summary>
    protected virtual void Reel(float delta) { }
    /// <summary>끝나거나 끊겼을 때 남은 것을 치우고 평소 자세로 돌아간다.</summary>
    protected abstract void CleanUp();

    private void Finish()
    {
        Running = false;
        Broken = false;
        CleanUp();
    }
}
