using System;
using Godot;

namespace Fisola;

/// <summary>
/// 나아가는 방향에서 검은 막이 밀려와 화면을 덮고, 할 일을 한 뒤 같은 흐름으로 지나가며 걷힌다.
/// </summary>
public partial class ScreenWipe : CanvasLayer
{
    public static void Run(Node owner, Vector2 heading, float closeTime, float openTime, Action whileDark)
    {
        var wipe = new ScreenWipe { Layer = 50, ProcessMode = ProcessModeEnum.Always };
        owner.AddChild(wipe);
        var screen = owner.GetViewport().GetVisibleRect().Size;
        var size = screen + Vector2.One * 40f;
        var cover = new ColorRect { Color = Colors.Black, Size = size, MouseFilter = Control.MouseFilterEnum.Ignore };
        wipe.AddChild(cover);

        var covering = Vector2.One * -20f;
        cover.Position = covering + heading * size;
        var tween = wipe.CreateTween().SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(cover, "position", covering, closeTime * 0.8f).SetDelay(closeTime * 0.2f);
        tween.TweenCallback(Callable.From(whileDark));
        tween.TweenInterval(0.08f);
        tween.TweenProperty(cover, "position", covering - heading * size, openTime);
        tween.TweenCallback(Callable.From(wipe.QueueFree));
    }
}
