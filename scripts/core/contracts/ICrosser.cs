using Godot;

namespace Fisola;

/// <summary>구역 사이의 길을 연출과 함께 지나갈 수 있는 대상. 지나는 동안에는 조작할 수 없고 다치지 않는다.</summary>
public interface ICrosser
{
    bool IsCrossing { get; }
    /// <summary>스스로 가려는 방향. 물에 떠밀리기만 할 때는 0이다.</summary>
    Vector2 Heading { get; }
    void BeginCrossing();
    /// <summary>길을 따라 옮긴다. onFoot이면 걷는 모습으로 보인다.</summary>
    void CarryTo(Vector2 globalPosition, Vector2 velocity, bool onFoot);
    void EndCrossing(Vector2 velocity);
}
