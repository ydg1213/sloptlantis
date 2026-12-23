using Godot;

namespace Fisola;

/// <summary>공격 한 번이 무언가에 맞은 결과. Hurt가 false면 막힌 것이다.</summary>
public readonly record struct AttackHit(Node2D Target, int Damage, bool Hurt, bool Heavy);
