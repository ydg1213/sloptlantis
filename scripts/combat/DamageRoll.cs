using Godot;

namespace Fisola;

/// <summary>
/// 정수 피해에 작은 비율을 얹는다. 한 번에 못 더한 소수는 남겨 두었다가 1이 모이면 더한다.
/// 1 피해에 6%면 열일곱 번에 한 번 2가 된다.
/// </summary>
public struct DamageRoll
{
    private float _carry;

    public int Next(int damage, float rate)
    {
        _carry += damage * rate;
        int extra = Mathf.FloorToInt(_carry + 0.0001f);
        _carry -= extra;
        return damage + extra;
    }
}
