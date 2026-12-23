using Godot;

namespace Fisola;

/// <summary>무너지는 크라켄의 얼굴에서 사내가 떨어져 나오는 장면. 이어지는 대사 도중에 일어서서 영혼을 불태운다.</summary>
public partial class SplitEntrance : BossEntrance
{
    [Export] public KrakenPhase Kraken { get; set; }
    [Export] public DuelPhase Human { get; set; }
    [Export] public SoulFlame Flame { get; set; }
    [Export] public StringName FallPose = "air";
    [Export] public StringName KneelPose = "defeated";
    [Export] public StringName StandPose = "stand";
    [Export] public StringName ReadyPose = "windup";
    /// <summary>사내가 일어서는 대사, 불길이 이는 대사, 불길이 터지는 대사의 번호(0부터).</summary>
    [Export] public int RiseLine = 3;
    [Export] public int BurnLine = 5;
    [Export] public int FlareLine = 6;
    [Export] public float FallTime = 0.8f;

    private StageActor _man;

    protected override void Perform(Tween tween)
    {
        // 얼굴이 갈라지며 빛이 샌다.
        for (int i = 0; i < 4; i++)
        {
            float power = 2f + i;
            tween.TweenCallback(Callable.From(() =>
            {
                Stage.Shake(power, 0.3f);
                Kraken.Flare();
                Splash.Burst(this, Vector2.Up, 16, 130f, new Color(0.6f, 0.95f, 1f), 0f, 120f, 180f, Kraken.CorePosition);
            }));
            tween.TweenInterval(0.24f - i * 0.04f);
        }
        tween.TweenCallback(Callable.From(BreakOut));

        var from = Kraken.CorePosition;
        var to = new Vector2(Stage.ClampX(LandingX(from.X), 40f), Stage.Floor - Human.Fighter.HalfHeight);
        tween.TweenMethod(Callable.From<float>(t => Fall(from, to, t)), 0f, 1f, FallTime);
        tween.TweenCallback(Callable.From(Land));
        tween.TweenInterval(1f);
    }

    /// <summary>플레이어와 겹치지 않게, 얼굴 아래에서 플레이어 반대쪽으로 떨어진다.</summary>
    private float LandingX(float x) => Mathf.Abs(Stage.PlayerPosition.X - x) > 70f ? x : Stage.PlayerPosition.X + (Stage.PlayerPosition.X > Stage.Arena.GetCenter().X ? -80f : 80f);

    private void BreakOut()
    {
        Kraken.LetGo();
        _man = StageActor.Of(Human.Fighter, FallPose);
        AddChild(_man);
        _man.GlobalPosition = Kraken.CorePosition;
        _man.Trailing = true;
        Stage.Shake(7f, 0.6f);
        Stage.Place(new ShockRing { Color = new Color(0.7f, 0.9f, 1f), Radius = 120f }, Kraken.CorePosition);
        // 갑주 조각이 튄다.
        Splash.Burst(this, Vector2.Up, 26, 200f, new Color(0.2f, 0.25f, 0.5f), 0f, 380f, 80f, Kraken.CorePosition);
        Splash.Burst(this, Vector2.Up, 14, 170f, new Color(0.85f, 0.9f, 1f), 0f, 380f, 80f, Kraken.CorePosition);
    }

    private void Fall(Vector2 from, Vector2 to, float t)
    {
        // 튀어나올 때 잠깐 떠올랐다가 점점 빨리 떨어진다.
        float height = Mathf.Lerp(from.Y, to.Y, t * t) - Mathf.Sin(t * Mathf.Pi) * 26f;
        _man.GlobalPosition = new Vector2(Mathf.Lerp(from.X, to.X, t), height);
        _man.Sprite.Rotation = Mathf.Lerp(-0.9f, 0f, Mathf.SmoothStep(0f, 1f, t)) * (_man.Sprite.FlipH ? -1f : 1f);
    }

    private void Land()
    {
        _man.Trailing = false;
        _man.Sprite.Rotation = 0f;
        _man.Face(Stage.PlayerPosition.X);
        _man.Pose = KneelPose;
        Stage.Shake(5f, 0.35f);
        Stage.Dust(_man.GlobalPosition.X - 8f, -1f, 14, 130f);
        Stage.Dust(_man.GlobalPosition.X + 8f, 1f, 14, 130f);
    }

    public override void OnLine(int index)
    {
        if (_man == null)
            return;
        if (index == RiseLine)
        {
            _man.Pose = StandPose;
        }
        else if (index == BurnLine)
        {
            var aura = new SoulFlame { ShowBehindParent = true };
            _man.AddChild(aura);
            aura.Burning = true;
            Stage.Shake(2f, 0.8f);
        }
        else if (index == FlareLine)
        {
            _man.Pose = ReadyPose;
            Stage.Shake(6f, 0.5f);
            Stage.Place(new ShockRing { Color = new Color(0.4f, 0.8f, 1f), Radius = 110f }, _man.GlobalPosition);
            SoulFlame.Flare(this, _man.GlobalPosition);
        }
    }

    public override void Conclude()
    {
        Human.EnterAt(_man.GlobalPosition.X);
        Flame.Burning = true;
        Clear();
    }

    protected override void Clear()
    {
        _man?.QueueFree();
        _man = null;
    }
}
