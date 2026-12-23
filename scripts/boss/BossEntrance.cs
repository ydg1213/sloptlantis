using System;
using Godot;

namespace Fisola;

/// <summary>
/// 페이즈가 시작되기 전에 보여 주는 장면. 끝나면 대사가 나오고, 대사가 끝나면 싸움이 시작된다.
/// 새 장면은 이 클래스를 상속해 Perform에 순서를 적으면 된다. 장면 동안 플레이어는 멈춰 있고 다치지 않는다.
/// </summary>
public abstract partial class BossEntrance : Node2D
{
    protected BossStage Stage { get; private set; }

    private Tween _tween;

    public void Play(BossStage stage, Action finished)
    {
        Cancel();
        Stage = stage;
        _tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        Perform(_tween);
        _tween.TweenCallback(Callable.From(finished));
    }

    /// <summary>장면을 끊고 남은 것을 치운다.</summary>
    public void Cancel()
    {
        _tween?.Kill();
        _tween = null;
        Clear();
    }

    protected abstract void Perform(Tween tween);

    /// <summary>장면에 나온 것들을 치운다. 여러 번 불려도 된다.</summary>
    protected abstract void Clear();

    /// <summary>장면 뒤 대사가 하나 나올 때마다 불린다.</summary>
    public virtual void OnLine(int index) { }

    /// <summary>대사까지 끝나 싸움이 시작되기 직전에 불린다.</summary>
    public virtual void Conclude() => Clear();
}
