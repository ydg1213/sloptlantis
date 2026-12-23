using Godot;

namespace Fisola;

/// <summary>몸과 따로 떨어진 약점. 맞으면 페이즈의 체력이 줄고 신호를 보낸다. 플레이어의 길을 막지 않는다.</summary>
public partial class BossHurtbox : StaticBody2D, IDamageable, IAfflictable
{
    [Signal] public delegate void StruckEventHandler(int amount);

    [Export] public BossPhase Phase { get; set; }

    /// <summary>막고 있는 동안에는 맞아도 다치지 않는다. 맞은 사실은 그대로 알린다.</summary>
    public bool Guarded { get; set; }

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = 0;
    }

    /// <summary>맞을 수 있는지. 나타나 있을 때만 켠다.</summary>
    public void SetExposed(bool exposed) => SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, exposed ? PhysicsLayers.Enemy : 0u);

    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (!Phase.IsVulnerable)
            return false;
        // 받아치기처럼 세기만 보는 쪽도 있으므로, 짧은 무적 중이어도 맞은 사실은 알린다.
        EmitSignal(SignalName.Struck, amount);
        return !Guarded && Phase.IsVulnerable && Phase.Health.TakeDamage(amount, sourcePosition);
    }

    public bool IsDefeated => Phase.Health.IsDepleted;

    public bool Afflict(int amount, Vector2 sourcePosition) => !Guarded && Phase.IsVulnerable && Phase.Health.TakeDamage(amount, sourcePosition);
}
