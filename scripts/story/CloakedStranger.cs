using System;
using Godot;

namespace Fisola;

/// <summary>망토를 두른 사람의 겉모습. 다가와 서고, 할 말이 끝나면 물러나며 사라진다. 노드 위치가 몸의 가운데다.</summary>
public partial class CloakedStranger : Node2D
{
    [Export] public AnimatedSprite2D Sprite { get; set; }
    [Export] public StringName WalkAnimation = "cloak_walk";
    [Export] public StringName FloatAnimation = "cloak_float";
    /// <summary>걷기 동작 가운데 가만히 서 있을 때 보여 줄 장면.</summary>
    [Export] public int StandingFrame = 6;
    [Export] public float WalkDistance = 34f;
    [Export] public float WalkTime = 0.9f;

    private bool _onFoot;

    /// <summary>side는 플레이어가 있는 쪽이다(오른쪽 1, 왼쪽 -1).</summary>
    public void Appear(float side, bool onFoot, Action arrived)
    {
        _onFoot = onFoot;
        Modulate = Colors.Transparent;
        Sprite.FlipH = side < 0f;
        Walk(-side * WalkDistance, 0f, 1f, () =>
        {
            Stand();
            arrived();
        });
    }

    public void Leave(Action left)
    {
        float away = Sprite.FlipH ? 1f : -1f;
        Sprite.FlipH = !Sprite.FlipH;
        Walk(0f, away * WalkDistance, 0f, left);
    }

    private void Stand()
    {
        if (!_onFoot)
            return;
        Sprite.Pause();
        Sprite.Frame = StandingFrame;
    }

    private void Walk(float fromX, float toX, float alpha, Action done)
    {
        Sprite.Play(_onFoot ? WalkAnimation : FloatAnimation);
        Sprite.Position = new Vector2(fromX, Sprite.Position.Y);
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(Sprite, "position:x", toX, WalkTime);
        tween.TweenProperty(this, "modulate:a", alpha, WalkTime * 0.7f);
        tween.Chain().TweenCallback(Callable.From(done));
    }
}
