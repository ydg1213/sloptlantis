using Godot;

namespace Fisola;

/// <summary>때리고 맞는 소리. 공격과 능력은 결과만 알리고, 어떤 소리를 낼지는 여기서 정한다.</summary>
public partial class CombatSounds : Node
{
    [Export] public AttackComponent Attack { get; set; }
    [Export] public HealthComponent Health { get; set; }

    [ExportGroup("때릴 때")]
    [Export] public SoundEffect Hit { get; set; }
    [Export] public SoundEffect HeavyHit { get; set; }
    /// <summary>맞혔지만 방패 등에 막혀 피해를 주지 못했을 때.</summary>
    [Export] public SoundEffect Blocked { get; set; }
    /// <summary>이 피해량부터 센 소리가 난다.</summary>
    [Export] public int HeavyDamage = 3;

    [ExportGroup("맞을 때")]
    [Export] public SoundEffect Hurt { get; set; }
    [Export] public SoundEffect Faint { get; set; }

    public override void _Ready()
    {
        Attack.Landed += Report;
        Health.Damaged += (_, _) => Play(Health.IsDepleted ? Faint : Hurt);
        Health.ShieldBroken += () => Play(Blocked);
    }

    /// <summary>공격이 무언가에 맞은 결과를 알린다.</summary>
    public void Report(int damage, bool hurt) => Play(!hurt ? Blocked : damage >= HeavyDamage ? HeavyHit : Hit);

    private void Play(SoundEffect sound) => SoundBoard.Of(this)?.Play(sound);
}
