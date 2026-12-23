using System.Collections.Generic;
using Godot;

namespace Fisola;

/// <summary>숨은 채로 바닥 곳곳에서 거품 기둥을 올린다. 두 번째 막은 첫 번째 막의 빈자리로 오르므로 옆으로 한 칸 옮겨야 한다.</summary>
public partial class BubbleCurtainMove : VentMove
{
    [Export] public float Spacing = 88f;
    [Export] public float Width = 36f;
    [Export] public float WarnTime = 0.95f;
    [Export] public float LiveTime = 0.5f;
    [Export] public int Curtains = 2;
    [Export] public int EnragedCurtains = 3;
    [Export] public float Interval = 1.6f;

    private float _first;

    protected override void BeginAttack()
    {
        _first = Stage.PlayerPosition.X;
        Raise(0);
    }

    protected override bool Attack(float delta)
    {
        int curtains = Enraged ? EnragedCurtains : Curtains;
        foreach (var vent in Vents)
            vent.Stirring = 0.8f;
        for (int i = 1; i < curtains; i++)
        {
            if (PassedAttack(i * Interval))
                Raise(i);
        }
        return Elapsed > (curtains - 1) * Interval + WarnTime + LiveTime + 0.4f;
    }

    private void Raise(int index)
    {
        Warn();
        bool first = true;
        foreach (float x in Columns(index))
        {
            Stage.Place(new BubbleColumn { Size = new Vector2(Width, Stage.Arena.Size.Y), Delay = WarnTime, LiveTime = LiveTime, Rose = first ? SoundStrike : null },
                new Vector2(x, Stage.Floor));
            first = false;
        }
    }

    /// <summary>첫 막은 플레이어가 있던 자리를 지나고, 다음 막은 반 칸씩 엇갈린다.</summary>
    private IEnumerable<float> Columns(int index)
    {
        float left = Stage.Arena.Position.X + Width / 2f;
        float x = left + Mathf.PosMod(_first + index % 2 * Spacing / 2f - left, Spacing);
        for (; x < Stage.Arena.End.X - Width / 2f; x += Spacing)
            yield return x;
    }
}
