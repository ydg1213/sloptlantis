using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 보스방. 노드 위치가 왼쪽 위 모서리다. 보스가 정해져 있으면 플레이어가 들어올 때 문을 닫고,
/// 보스가 쓰러지면 다시 열고, 그 뒤로는 닫지 않는다. 보스는 Appoint로 스스로 이 방을 맡는다.
/// </summary>
[Tool]
public partial class BossRoom : Area2D, IResettable
{
    [Signal] public delegate void FightStartedEventHandler();

    [Export] public Vector2 Size = new(320f, 200f);
    [Export] public Door[] Doors { get; set; } = System.Array.Empty<Door>();
    /// <summary>이 방의 보스를 쓰러뜨린 적이 있는지.</summary>
    public bool IsCleared => GameSession.HasFlag(GameSession.FlagFor(this));

    /// <summary>그 구역의 보스를 하나라도 쓰러뜨린 적이 있는지. 구역은 노드 이름으로 고른다.</summary>
    public static bool AnyClearedIn(string zoneName) =>
        GameSession.Flags.Any(flag => flag.StartsWith($"{zoneName}/{nameof(BossRoom)}@"));

    /// <summary>보스의 체력. 비어 있으면 아직 보스가 없는 방이다.</summary>
    private HealthComponent _boss;
    private bool _fighting;

    public override void _Ready()
    {
        RectCollision.Attach(this, Size);
        if (Engine.IsEditorHint())
            return;

        AddToGroup(Groups.Resettable);
        AddToGroup(Groups.BossRooms);
        CollisionMask = PhysicsLayers.Player;
        BodyEntered += _ => StartFight();
    }

    /// <summary>이 체력이 바닥나면 방을 깬 것으로 한다. 보스가 준비될 때 부른다.</summary>
    public void Appoint(HealthComponent boss)
    {
        _boss = boss;
        _boss.Depleted += OnBossDepleted;
    }

    private void OnBossDepleted()
    {
        GameSession.Raise(GameSession.FlagFor(this));
        ResetState();
    }

    public void ResetState()
    {
        _fighting = false;
        SetDoors(false);
    }

    private void StartFight()
    {
        if (_fighting || IsCleared || _boss == null || _boss.IsDepleted)
            return;
        _fighting = true;
        SetDoors(true);
        EmitSignal(SignalName.FightStarted);
    }

    private void SetDoors(bool closed)
    {
        foreach (var door in Doors)
            door.Closed = closed;
    }

    public override void _Draw()
    {
        if (Engine.IsEditorHint())
            DrawRect(new Rect2(Vector2.Zero, Size), Colors.Red, false, 3f);
    }
}
