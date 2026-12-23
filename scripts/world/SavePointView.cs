using Godot;

namespace Fisola;

/// <summary>세이브 포인트의 겉모습. 꺼짐, 켜지는 중, 켜짐을 보여 주고, 부활 지점이면 꼭대기 등을 밝힌다.</summary>
[Tool]
public partial class SavePointView : Node2D
{
    [Export] public AnimatedSprite2D Body { get; set; }
    [Export] public AnimatedSprite2D Beacon { get; set; }
    [Export] public Label Hint { get; set; }
    [Export] public string OffHint = "{interact} 켜기";
    [Export] public string OnHint = "{interact} 복구 지점으로 정하기";
    [Export] public string ActiveHint = "{interact} 저장하고 쉬기";
    [Export] public Color SparkColor = new(0.55f, 0.95f, 1f);

    private bool _starting;

    public override void _Ready() => Body.AnimationFinished += () =>
    {
        _starting = false;
        Body.Play("on");
    };

    public void Display(bool on, bool active, bool near)
    {
        if (!_starting)
            Body.Play(on ? "on" : "off");
        Beacon.Visible = active;
        Hint.Visible = near;
        Hint.Text = KeyBindings.Fill(active ? ActiveHint : on ? OnHint : OffHint);
    }

    /// <summary>눌렀을 때의 반응. 꺼져 있던 것이면 아래부터 불이 들어온다.</summary>
    public void Celebrate(bool wasOff)
    {
        if (wasOff)
        {
            _starting = true;
            Body.Play("start");
        }
        Splash.Burst(this, Vector2.Up, wasOff ? 16 : 8, 60f, SparkColor, -34f, 0f, 90f);
    }
}
