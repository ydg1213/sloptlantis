using Godot;

namespace Fisola;

/// <summary>
/// 공격 하나의 수치 묶음. 지상/수중, 일반/강공격이 각각 하나씩 가진다.
/// 새 공격은 이 리소스를 하나 더 만들면 되고 코드는 고치지 않는다.
/// </summary>
[GlobalClass]
public partial class AttackProfile : Resource
{
    [Export] public StringName Animation = "attack_land";
    /// <summary>위로 공격할 때 쓰는 동작. 비우면 Animation을 공격 방향으로 기울여 쓴다.</summary>
    [Export] public StringName UpAnimation = "";
    /// <summary>공격 방향을 정하는 규칙. 비우면 보는 쪽으로만 나간다.</summary>
    [Export] public AimRule Aim;
    [Export] public StringName EffectAnimation = "slash_land";
    /// <summary>이펙트 그림의 배율.</summary>
    [Export] public float EffectScale = 0.25f;
    [Export] public int Damage = 1;
    /// <summary>오른쪽을 볼 때 몸 중심에서 맞는 범위 중심까지의 거리.</summary>
    [Export] public Vector2 HitOffset = new(18f, 0f);
    [Export] public Vector2 HitSize = new(30f, 26f);
    /// <summary>휘두르기 전, 맞는 동안, 끝난 뒤의 시간(초).</summary>
    [Export] public float Windup = 0.07f;
    [Export] public float Active = 0.1f;
    [Export] public float Recovery = 0.13f;
    /// <summary>타격 순간 공격 방향으로 나가는 속도. 0이면 그대로 둔다.</summary>
    [Export] public float Lunge;
    /// <summary>위로 나갈 수 있는 최대 속도. 공격으로 점프보다 높이 오르지 못하게 한다.</summary>
    [Export] public float MaxRise;

    public float Duration => Windup + Active + Recovery;
}
