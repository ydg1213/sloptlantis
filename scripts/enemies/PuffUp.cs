using Godot;

namespace Fisola;

/// <summary>플레이어가 가까이 오면 잠시 신호를 준 뒤 몸을 부풀린다. 부푼 동안은 닿는 범위와 피해가 커진다. 부푼 모습은 그림(MonsterAnimator)이 맡는다.</summary>
public partial class PuffUp : Node, IThreat, IAttacker
{
    [Export] public CharacterBody2D Body { get; set; }
    [Export] public ContactDamage Contact { get; set; }
    [Export] public float Radius = 60f;
    [Export] public float WarnTime = 0.45f;
    [Export] public float PuffTime = 1.6f;
    [Export] public float RestTime = 1.2f;
    [Export] public float Growth = 1.8f;
    [Export] public int PuffedDamage = 2;

    private enum Phase { Calm, Warn, Puffed, Rest }

    private Phase _phase;
    private float _timer;
    private int _calmDamage;

    public bool IsThreatening => _phase == Phase.Warn;
    public bool IsAttacking => _phase == Phase.Puffed;

    public override void _Ready() => _calmDamage = Contact.Damage;

    public override void _PhysicsProcess(double delta)
    {
        _timer -= (float)delta;
        if (_phase == Phase.Calm)
        {
            if (EnemySight.Find(Body, Radius, true) != null)
                Begin(Phase.Warn, WarnTime);
        }
        else if (_timer <= 0f)
        {
            switch (_phase)
            {
                case Phase.Warn: Begin(Phase.Puffed, PuffTime); break;
                case Phase.Puffed: Begin(Phase.Rest, RestTime); break;
                default: _phase = Phase.Calm; break;
            }
        }

        bool puffed = _phase == Phase.Puffed;
        float size = Mathf.MoveToward(Contact.Scale.X, puffed ? Growth : 1f, 6f * (float)delta);
        Contact.Scale = Vector2.One * size;
        Contact.Damage = puffed ? PuffedDamage : _calmDamage;
    }

    private void Begin(Phase phase, float time)
    {
        _phase = phase;
        _timer = time;
    }
}
