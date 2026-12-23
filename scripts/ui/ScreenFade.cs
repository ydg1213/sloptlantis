using System;
using Godot;

namespace Fisola;

/// <summary>화면을 잠깐 검게 덮었다가 걷는다. 덮인 사이에 할 일을 넘겨받는다. 게임이 멈춰 있어도 움직인다.</summary>
public partial class ScreenFade : CanvasLayer
{
    public static void Run(Node owner, float time, Action whileDark, Action finished = null)
    {
        var fade = new ScreenFade { Layer = 50, ProcessMode = ProcessModeEnum.Always };
        var cover = new ColorRect { Color = new Color(0f, 0f, 0f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        cover.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        fade.AddChild(cover);
        owner.AddChild(fade);

        var tween = fade.CreateTween();
        tween.TweenProperty(cover, "color:a", 1f, time);
        tween.TweenCallback(Callable.From(whileDark));
        tween.TweenInterval(0.1f);
        tween.TweenProperty(cover, "color:a", 0f, time);
        tween.TweenCallback(Callable.From(() =>
        {
            fade.QueueFree();
            finished?.Invoke();
        }));
    }
}
