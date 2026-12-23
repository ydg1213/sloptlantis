using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 보스전의 한 페이즈. 체력(Health)과 기술 목록(Moves)을 갖고, 같은 기술을 잇달아 쓰지 않으며 하나씩 골라 쓴다.
/// 겉모습을 보이고 치우는 일은 상속한 클래스가 정한다.
/// </summary>
public abstract partial class BossPhase : Node2D
{
    /// <summary>체력이 바닥났을 때 한 번 보낸다.</summary>
    [Signal] public delegate void DefeatedEventHandler();

    [Export] public string Title = "";
    /// <summary>싸우기 전에 하는 말.</summary>
    [Export] public string[] OpeningLines { get; set; } = Array.Empty<string>();
    /// <summary>대사보다 먼저 보여 줄 장면. 있으면 장면과 대사 동안 플레이어가 멈추고, 대사는 눌러서 넘긴다.</summary>
    [Export] public BossEntrance Entrance { get; set; }
    [Export] public HealthComponent Health { get; set; }
    /// <summary>이 페이즈에 흐르는 곡.</summary>
    [Export] public MusicTrack Music { get; set; }
    /// <summary>true면 장면과 대사 동안은 조용하다가 싸움이 시작되는 순간 곡을 튼다.</summary>
    [Export] public bool MusicWaitsForFight { get; set; }
    /// <summary>기술과 기술 사이의 쉬는 시간(초).</summary>
    [Export] public float RestTime = 0.9f;
    /// <summary>체력이 이 비율 아래로 내려가면 빨라진다.</summary>
    [Export] public float RageBelow = 0.4f;
    [Export] public float RageSpeed = 1.25f;
    [Export] public SoundEffect RageSound { get; set; }
    [Export] public SoundEffect FallSound { get; set; }

    protected BossStage Stage { get; private set; }
    public bool Fighting { get; private set; }
    /// <summary>지금 때리면 체력이 줄어드는지.</summary>
    public bool IsVulnerable => Fighting && _transforming <= 0f;

    private BossMove[] _moves = Array.Empty<BossMove>();
    private BossMove _current;
    private BossMove _last;
    private float _rest;
    private float _transforming;
    private readonly Dictionary<BossMove, int> _unused = new();

    /// <summary>체력이 RageBelow 아래로 내려간 뒤인지.</summary>
    public bool IsEnraged { get; private set; }

    public override void _Ready()
    {
        _moves = GetNode("Moves").GetChildren().OfType<BossMove>().ToArray();
        Health.Depleted += OnDepleted;
    }

    public void Setup(BossStage stage) => Stage = stage;

    /// <summary>모습을 드러낸다. 아직 싸우지는 않는다.</summary>
    public abstract void Appear();

    /// <summary>모두 처음 상태로 돌리고 숨긴다.</summary>
    public virtual void Restart()
    {
        Stop();
        Health.Reset();
        _last = null;
        _transforming = 0f;
        _unused.Clear();
        IsEnraged = false;
    }

    public virtual void StartFighting()
    {
        Fighting = true;
        _rest = RestTime * 0.6f;
    }

    /// <summary>쓰러졌을 때의 모습.</summary>
    protected abstract void Fall();

    /// <summary>격노하는 순간. 변하는 모습을 보여 줄 시간(초)을 돌려주며, 그동안은 다치지도 공격하지도 않는다.</summary>
    protected virtual float Enrage() => 0f;

    /// <summary>쉬는 동안 하는 일(다가가기 등).</summary>
    protected virtual void Idle(float delta) { }

    public override void _PhysicsProcess(double delta)
    {
        if (!Fighting)
            return;
        if (_transforming > 0f)
        {
            _transforming -= (float)delta;
            return;
        }
        if (!IsEnraged && Health.Current <= Health.Max * RageBelow)
        {
            IsEnraged = true;
            Stage.Sound(RageSound);
            _transforming = Enrage();
            if (_transforming > 0f)
                DropMove();
            return;
        }
        float dt = (float)delta * (IsEnraged ? RageSpeed : 1f);
        if (_current != null)
        {
            if (!_current.Tick(dt))
                return;
            _last = _current;
            _current = null;
            _rest = RestTime;
            return;
        }
        Idle(dt);
        _rest -= dt;
        if (_rest <= 0f)
            Use(Pick());
    }

    private BossMove Pick()
    {
        var known = _moves.Where(move => IsEnraged ? !move.CalmOnly : !move.EnragedOnly).ToArray();
        var overdue = known.FirstOrDefault(move => move.MaxGap > 0 && _unused.GetValueOrDefault(move) >= move.MaxGap);
        if (overdue != null)
            return overdue;
        var choices = known.Where(move => move != _last).DefaultIfEmpty(known[0]).ToArray();
        return choices[Stage.Random.RandiRange(0, choices.Length - 1)];
    }

    private void Use(BossMove move)
    {
        foreach (var other in _moves)
            _unused[other] = other == move ? 0 : _unused.GetValueOrDefault(other) + 1;
        _current = move;
        move.Begin(Stage, IsEnraged);
    }

    private void DropMove()
    {
        _current?.Cancel();
        _current = null;
        _rest = RestTime * 0.5f;
    }

    private void Stop()
    {
        Fighting = false;
        DropMove();
    }

    private void OnDepleted()
    {
        Stop();
        Stage.Sound(FallSound);
        Fall();
        EmitSignal(SignalName.Defeated);
    }
}
