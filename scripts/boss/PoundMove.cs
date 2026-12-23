using Godot;

namespace Fisola;

/// <summary>
/// 일어섰다가 앞발로 땅을 내리찍어 양쪽으로 물결을 보낸다.
/// 격노하면 여러 번 내리찍고, 그때마다 위에서 조각이 떨어진다.
/// </summary>
public partial class PoundMove : BossMove
{
    [Export] public BossFighter Fighter { get; set; }
    [Export] public StringName WarnPose = "rear";
    [Export] public StringName PoundPose = "slam";
    [Export] public float WarnTime = 0.7f;
    [Export] public float NextWarnTime = 0.55f;
    [Export] public float HoldTime = 0.45f;
    [Export] public float Recovery = 0.7f;
    [Export] public int Pounds = 1;
    [Export] public int EnragedPounds = 3;
    [Export] public float WaveSpeed = 170f;
    /// <summary>물결의 재질. GroundWave.Theme을 본다.</summary>
    [Export] public StringName WaveTheme = "wave_dust";
    [Export] public Color WaveColor = new(0.75f, 0.55f, 0.35f);
    /// <summary>격노했을 때 한 번 내리찍을 때마다 떨어지는 조각 수.</summary>
    [Export] public int EnragedShards = 4;
    [Export] public float ShardSpeed = 60f;
    [Export] public float ShardGravity = 160f;
    /// <summary>내리찍는 순간 몸에 닿은 플레이어도 다치는지.</summary>
    [Export] public bool Crushes;
    [Export] public float CrushTime = 0.12f;

    [ExportGroup("격노 그림")]
    [Export] public SpriteFrames ShardArt { get; set; }
    [Export] public StringName[] ShardAnimations { get; set; } = { "shard_cold", "shard_warm" };
    [Export] public SpriteFrames WaveArt { get; set; }
    [Export] public Texture2D Grains { get; set; }

    private float _strikeAt;
    private int _left;

    protected override void OnBegin()
    {
        _left = Enraged ? EnragedPounds : Pounds;
        Rise(WarnTime);
    }

    protected override bool Step(float delta)
    {
        if (Passed(_strikeAt))
            Pound();
        if (Crushes)
            Fighter.Body.Live = Time >= _strikeAt && Time < _strikeAt + CrushTime;
        if (_left > 0)
        {
            if (Time > _strikeAt + HoldTime)
                Rise(NextWarnTime);
            return false;
        }
        if (Time < _strikeAt + HoldTime + Recovery)
            return false;
        Fighter.Relax();
        return true;
    }

    private void Rise(float warning)
    {
        _strikeAt = Time + warning;
        _left--;
        Fighter.FaceTowards(Stage.PlayerPosition.X);
        Fighter.Velocity = new Vector2(0f, Fighter.Velocity.Y);
        Fighter.Threatening = true;
        Fighter.Pose = WarnPose;
        Warn();
    }

    private void Pound()
    {
        Fighter.Threatening = false;
        Fighter.Pose = PoundPose;
        SoundStrike();
        foreach (float side in new[] { -1f, 1f })
            Stage.Place(new GroundWave { Speed = WaveSpeed * side, Theme = WaveTheme, Art = Enraged ? WaveArt : null }, new Vector2(Fighter.GlobalPosition.X + side * 34f, Stage.Floor));
        Splash.Burst(Fighter, Vector2.Up, 22, 120f, WaveColor.Lightened(0.3f), Fighter.HalfHeight, 220f, 80f);
        if (Enraged && Grains != null)
            GlitchPaint.Burst(Fighter, Grains, Fighter.GlobalPosition + new Vector2(0f, Fighter.HalfHeight), Vector2.Up, 14, 150f, 260f, 75f);
        for (int i = 0; Enraged && i < EnragedShards; i++)
        {
            // 첫 조각은 플레이어 위로, 나머지는 아무 데나 떨어진다.
            float x = i == 0 ? Stage.PlayerPosition.X : Stage.Random.RandfRange(Stage.Arena.Position.X, Stage.Arena.End.X);
            Stage.Place(new GlitchShard
            {
                Velocity = new Vector2(0f, ShardSpeed),
                Gravity = ShardGravity,
                Art = ShardArt,
                Animation = ShardAnimations[i % ShardAnimations.Length],
            }, new Vector2(Stage.ClampX(x, 12f), Stage.Arena.Position.Y + 8f));
        }
    }

    public override void Cancel() => Fighter.Relax();
}
