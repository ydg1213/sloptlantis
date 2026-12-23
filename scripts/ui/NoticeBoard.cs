using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>얻은 것의 이름과 설명을 화면 위쪽에 잠깐 보여 준다. 여러 개가 겹치면 차례로 보여 준다.</summary>
public partial class NoticeBoard : Label, INoticeBoard
{
    [Export] public float ShowTime = 3f;

    private readonly Queue<string> _waiting = new();
    private bool _showing;

    public override void _Ready()
    {
        AddToGroup(Groups.Notices);
        Modulate = Colors.Transparent;
    }

    public void ShowNotice(string title, string text)
    {
        _waiting.Enqueue($"{title}\n{text}");
        if (!_showing)
            ShowNext();
    }

    private void ShowNext()
    {
        _showing = _waiting.TryDequeue(out string next);
        if (!_showing)
            return;
        Text = next;
        var tween = CreateTween();
        tween.TweenProperty(this, "modulate:a", 1f, 0.2f);
        tween.TweenInterval(ShowTime);
        tween.TweenProperty(this, "modulate:a", 0f, 0.4f);
        tween.TweenCallback(Callable.From(ShowNext));
    }
}
