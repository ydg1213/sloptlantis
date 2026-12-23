using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 보스전의 진행. 보스방에서 싸움이 시작되면 페이즈를 차례로 넘기고, 페이즈 사이에 대사와 회복을 끼운다.
/// 문을 닫고 처치를 기록하는 일은 BossRoom이 한다. 노드 위치가 싸움터 바닥의 가운데다.
/// </summary>
public partial class BossFight : Node2D, IResettable
{
    [Export] public BossRoom Room { get; set; }
    [Export] public Vector2 ArenaSize = new(480f, 192f);
    [Export] public BossPhase[] Phases { get; set; } = System.Array.Empty<BossPhase>();
    [Export] public BossBar Bar { get; set; }
    /// <summary>대사에 이름을 적지 않았을 때 말하는 사람.</summary>
    [Export] public string Speaker = "???";
    /// <summary>연출을 시작하기 전에 플레이어가 땅에 내려설 때까지 기다리는 최대 시간(초).</summary>
    [Export] public float LandingWait = 1.2f;
    [Export] public string[] EndingLines { get; set; } = System.Array.Empty<string>();

    private BossStage _stage;
    private int _index;
    /// <summary>처음으로 되돌릴 때마다 늘어난다. 그 전에 예약해 둔 일은 번호가 달라서 무시된다.</summary>
    private int _attempt;

    private ICrosser _held;

    private IDialogue Dialogue => GetTree().GetFirstNodeInGroup(Groups.Dialogue) as IDialogue;
    private IJukebox Jukebox => GetTree().GetFirstNodeInGroup(Groups.Jukebox) as IJukebox;

    public override void _Ready()
    {
        AddToGroup(Groups.Resettable);
        var corner = GlobalPosition - new Vector2(ArenaSize.X / 2f, ArenaSize.Y);
        _stage = new BossStage(this, new Rect2(corner, ArenaSize));
        foreach (var phase in Phases)
        {
            phase.Setup(_stage);
            phase.Defeated += OnPhaseDefeated;
        }
        Room.Appoint(Phases[^1].Health);
        Room.FightStarted += OnFightStarted;
        ResetState();
    }

    public void ResetState()
    {
        _attempt++;
        bool wasFighting = Bar.Visible;
        _index = 0;
        Bar.Hide();
        Jukebox?.EndFeature();
        LetGo();
        foreach (var phase in Phases)
        {
            phase.Entrance?.Cancel();
            phase.Restart();
        }
        if (wasFighting)
        {
            Dialogue?.Hush();
            (GetViewport().GetCamera2D() as ZoneCamera)?.Release();
        }
        if (!Room.IsCleared)
            Phases[0].Appear();
    }

    private void OnFightStarted()
    {
        (GetViewport().GetCamera2D() as ZoneCamera)?.Confine(_stage.Arena.Position.X, _stage.Arena.End.X);
        Introduce();
    }

    /// <summary>페이즈를 소개한다. 싸움은 대사가 끝나야 시작된다.</summary>
    private void Introduce()
    {
        var phase = Phases[_index];
        Jukebox?.Feature(phase.MusicWaitsForFight ? null : phase.Music);
        if (phase.Entrance is { } entrance)
        {
            Perform(phase, entrance);
            return;
        }
        phase.Appear();
        Bar.Show(phase.Title, phase.Health);
        Say(phase.OpeningLines, false, () => Begin(phase));
    }

    /// <summary>플레이어를 멈춰 세우고 장면과 대사를 보여 준 뒤 싸움을 시작한다.</summary>
    private void Perform(BossPhase phase, BossEntrance entrance)
    {
        int attempt = _attempt;
        Bar.Hide();
        Hold();
        entrance.Play(_stage, () => Say(phase.OpeningLines, true, () =>
        {
            entrance.Conclude();
            phase.Appear();
            Bar.Show(phase.Title, phase.Health);
            // 대사를 넘긴 그 입력으로 뛰거나 공격하지 않도록 잠깐 뒤에 풀어 준다.
            GetTree().CreateTimer(0.12, false, true).Timeout += () =>
            {
                if (!IsInstanceValid(this) || attempt != _attempt)
                    return;
                LetGo();
                Begin(phase);
            };
        }, entrance.OnLine));
    }

    private void Begin(BossPhase phase)
    {
        Jukebox?.Feature(phase.Music);
        phase.StartFighting();
    }

    private void Hold()
    {
        if (GetTree().GetFirstNodeInGroup(Groups.Player) is not Node2D player || player is not ICrosser crosser)
            return;
        _held = crosser;
        crosser.BeginCrossing();
        // 한 걸음 내딛듯 싸움터 가운데를 바라보게 한 뒤 세운다.
        float way = player.GlobalPosition.X < _stage.Arena.GetCenter().X ? 1f : -1f;
        crosser.CarryTo(player.GlobalPosition, new Vector2(way * 30f, 0f), true);
        GetTree().CreateTimer(0.08, false, true).Timeout += () =>
        {
            if (IsInstanceValid(this) && _held != null)
                _held.CarryTo(player.GlobalPosition, Vector2.Zero, true);
        };
    }

    private void LetGo()
    {
        _held?.EndCrossing(Vector2.Zero);
        _held = null;
    }

    private void OnPhaseDefeated()
    {
        ClearShots();
        Jukebox?.Feature(null);
        _index++;
        if (_index < Phases.Length)
        {
            After(1.4f, () => Proceed(LandingWait));
            return;
        }
        Bar.Hide();
        // 앞 페이즈가 남긴 것(잔해)은 먼저 치우고, 다 치운 뒤에 화면을 풀어 준다.
        foreach (var phase in Phases[..^1].OfType<IFarewell>())
            phase.Leave();
        After(Phases.Length > 1 ? 2.6f : 0.8f, () =>
        {
            (GetViewport().GetCamera2D() as ZoneCamera)?.Release();
            Jukebox?.EndFeature();
        });
        After(0.8f, () => Say(EndingLines, false, () => (Phases[^1] as IFarewell)?.Leave()));
    }

    /// <summary>플레이어를 회복시키고 다음 페이즈로 넘어간다. 연출이 있으면 땅에 내려설 때까지 기다린다.</summary>
    private void Proceed(float patience)
    {
        var player = GetTree().GetFirstNodeInGroup(Groups.Player);
        if (Phases[_index].Entrance != null && patience > 0f && player is IMotionStatus { IsGrounded: false })
        {
            After(0.05f, () => Proceed(patience - 0.05f));
            return;
        }
        (player as IRestable)?.Rest();
        Introduce();
    }

    private void Say(string[] lines, bool waitForKey, System.Action then, System.Action<int> lineShown = null)
    {
        int attempt = _attempt;
        void Continue()
        {
            if (attempt == _attempt)
                then();
        }

        if (Dialogue is { } dialogue)
            dialogue.Say(DialogueLine.Read(lines, Speaker), waitForKey, Continue, lineShown);
        else
            Continue();
    }

    private void After(float seconds, System.Action then)
    {
        int attempt = _attempt;
        GetTree().CreateTimer(seconds, false, true).Timeout += () =>
        {
            // 기다리는 동안 플레이어가 쓰러졌으면 부활이 처음으로 되돌리므로 이어 가지 않는다.
            if (IsInstanceValid(this) && attempt == _attempt && GetTree().GetFirstNodeInGroup(Groups.Player) is IMotionStatus { IsDown: false })
                then();
        };
    }

    private void ClearShots()
    {
        foreach (var leftover in GetChildren().OfType<IResettable>())
            leftover.ResetState();
    }
}
