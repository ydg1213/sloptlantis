using Godot;

namespace Fisola;

/// <summary>
/// 체력과 피격 무적만 맡는다. 체력은 반 칸 단위 정수다(6 = 하트 3칸).
/// 넉백이나 깜빡임 같은 반응은 신호를 받은 다른 노드가 처리한다.
/// </summary>
public partial class HealthComponent : Node, IDamageable, IReadOnlyHealth
{
    [Signal] public delegate void DamagedEventHandler(int amount, Vector2 sourcePosition);
    [Signal] public delegate void DepletedEventHandler();
    [Signal] public delegate void ShieldBrokenEventHandler();
    /// <summary>쓰러질 피해를 대신 받아 준 것이 있을 때.</summary>
    [Signal] public delegate void RescuedEventHandler();
    /// <summary>쉬거나 부활해서 처음 상태로 돌아왔을 때.</summary>
    [Signal] public delegate void RestoredEventHandler();

    [Export] public int MaxHealth = 6;
    /// <summary>맞은 뒤 무적 시간(초). 0이면 무적 없음.</summary>
    [Export] public float InvincibleTime = 0.8f;

    /// <summary>true면 다음 피해를 한 번 막고 꺼진다. 막아도 무적 시간은 생긴다.</summary>
    public bool Shielded { get; set; }
    /// <summary>true면 쓰러질 피해를 한 번 없던 일로 하고 꺼진다.</summary>
    public bool Rescue { get; set; }
    public int Current { get; private set; }
    public int Max => MaxHealth;
    public bool IsInvincible => InvincibleRemaining > 0f;
    public float InvincibleRemaining { get; private set; }
    public bool IsDepleted => Current <= 0;

    public override void _Ready() => Current = MaxHealth;

    public override void _PhysicsProcess(double delta)
    {
        if (InvincibleRemaining > 0f)
            InvincibleRemaining = Mathf.Max(0f, InvincibleRemaining - (float)delta);
    }

    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (amount <= 0 || IsDepleted || IsInvincible)
            return false;

        if (Shielded)
        {
            Shielded = false;
            InvincibleRemaining = InvincibleTime;
            EmitSignal(SignalName.ShieldBroken);
            return false;
        }

        if (Rescue && amount >= Current)
        {
            Rescue = false;
            InvincibleRemaining = InvincibleTime * 2f;
            EmitSignal(SignalName.Rescued);
            return false;
        }

        Current = Mathf.Max(0, Current - amount);
        EmitSignal(SignalName.Damaged, amount, sourcePosition);

        if (IsDepleted)
            EmitSignal(SignalName.Depleted);
        else
            InvincibleRemaining = InvincibleTime;
        return true;
    }

    public void Heal(int amount) => Current = Mathf.Min(MaxHealth, Current + Mathf.Max(0, amount));

    /// <summary>최대 체력을 올리고 가득 채운다.</summary>
    public void RaiseMax(int amount)
    {
        MaxHealth += amount;
        Current = MaxHealth;
    }

    /// <summary>최대 체력을 조금 바꾼다. 늘면 그만큼만 차고, 줄어도 쓰러지지는 않는다.</summary>
    public void ChangeMax(int amount)
    {
        MaxHealth += amount;
        Current = Mathf.Clamp(Current + Mathf.Max(0, amount), 0, MaxHealth);
    }

    public void Reset()
    {
        Current = MaxHealth;
        InvincibleRemaining = 0f;
        EmitSignal(SignalName.Restored);
    }
}
