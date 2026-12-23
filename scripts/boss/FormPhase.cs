using Godot;

namespace Fisola;

/// <summary>체력이 줄면 겉모습이 바뀌며 강해지는 지상형 페이즈. 바뀌는 동안에는 다치지도 공격하지도 않는다.</summary>
public partial class FormPhase : DuelPhase
{
    [Export] public SpriteFrames CalmFrames { get; set; }
    /// <summary>강해진 뒤의 그림. 비워 두면 겉모습은 그대로다.</summary>
    [Export] public SpriteFrames RageFrames { get; set; }
    [Export] public StringName RagePose = "";
    [Export] public float TransformTime = 1.4f;
    /// <summary>모습이 바뀌는 순간. TransformTime보다 짧아야 한다.</summary>
    [Export] public float ChangeTime = 0.8f;
    /// <summary>바뀌는 순간 튀는 조각의 색과 화면이 흔들리는 폭.</summary>
    [Export] public Color ChangeColor = Colors.White;
    [Export] public float ChangeShake = 5f;

    private Tween _changing;

    public override void Restart()
    {
        base.Restart();
        _changing?.Kill();
        if (CalmFrames != null)
            Fighter.Wear(CalmFrames);
    }

    protected override float Enrage()
    {
        // 하던 기술이 정리된 뒤에 자세를 잡도록 한 박자 늦춘다.
        _changing = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        _changing.TweenInterval(0.05f);
        _changing.TweenCallback(Callable.From(Brace));
        _changing.TweenInterval(ChangeTime);
        _changing.TweenCallback(Callable.From(Change));
        _changing.TweenInterval(TransformTime - ChangeTime - 0.1f);
        _changing.TweenCallback(Callable.From(Fighter.Relax));
        return TransformTime;
    }

    private void Brace()
    {
        Fighter.Relax();
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Pose = RagePose;
    }

    private void Change()
    {
        if (RageFrames != null)
            Fighter.Wear(RageFrames);
        Stage.Shake(ChangeShake, 0.4f);
        Splash.Burst(Fighter, Vector2.Up, 36, 170f, ChangeColor, 0f, 240f, 180f);
        OnChanged();
    }

    /// <summary>모습이 바뀌는 순간 더 할 일.</summary>
    protected virtual void OnChanged() { }
}
