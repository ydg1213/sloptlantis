using Godot;

namespace Fisola;

/// <summary>저장되면 잠깐 나타났다 사라지는 글자.</summary>
public partial class SaveNotice : Label
{
    [Export] public SaveKeeper Keeper { get; set; }
    [Export] public float ShowTime = 1.2f;

    private Tween _tween;

    public override void _Ready()
    {
        Modulate = Colors.Transparent;
        Keeper.Saved += Flash;
    }

    private void Flash()
    {
        _tween?.Kill();
        Modulate = Colors.White;
        _tween = CreateTween();
        _tween.TweenInterval(ShowTime);
        _tween.TweenProperty(this, "modulate:a", 0f, 0.5f);
    }
}
