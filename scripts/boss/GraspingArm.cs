using System;
using Godot;

namespace Fisola;

/// <summary>바닥에서 솟아 상대를 휘감는 크라켄의 팔. Grown을 0에서 1로 올리면 Goal까지 뻗는다. 전역 좌표로 그린다.</summary>
public partial class GraspingArm : Node2D
{
    private const int Points = 26;
    /// <summary>그림 한 장에 나란히 든 촉수의 수.</summary>
    private const float Frames = 4f;

    public Texture2D Texture { get; set; }
    public Vector2 Root { get; set; }
    /// <summary>휘감을 곳.</summary>
    public Vector2 Goal { get; set; }
    /// <summary>뿌리에서 옆으로 부푸는 정도. 부호가 휘는 쪽이다.</summary>
    public float Bow { get; set; } = 40f;
    public float Width { get; set; } = 17f;
    public float Grown { get; set; }

    private float _time;

    public override void _Ready() => TopLevel = true;

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    /// <summary>뿌리에서 부풀어 올라 Goal에 닿은 뒤, 남은 끝은 상대를 한 바퀴 감는다.</summary>
    private Vector2 At(float t)
    {
        const float wrap = 0.72f;
        var side = new Vector2(Bow, 0f);
        if (t < wrap)
        {
            float u = t / wrap;
            var control = Root.Lerp(Goal, 0.45f) + side + new Vector2(Mathf.Sin(_time * 5f + Bow) * 5f, -14f);
            return Root.Lerp(control, u).Lerp(control.Lerp(Edge(0f), u), u);
        }
        return Edge((t - wrap) / (1f - wrap));
    }

    private Vector2 Edge(float turn)
    {
        float angle = turn * 5.2f * -Mathf.Sign(Bow);
        return Goal + new Vector2(Mathf.Cos(angle) * 12f * Mathf.Sign(Bow), Mathf.Sin(angle) * 4f - turn * 13f);
    }

    public override void _Draw()
    {
        if (Grown < 0.03f)
            return;
        var points = new Vector2[Points * 2];
        var uvs = new Vector2[Points * 2];
        var indices = new int[(Points - 1) * 6];
        for (int i = 0; i < Points; i++)
        {
            float t = i / (Points - 1f);
            var at = At(t * Grown);
            var side = (At(t * Grown + 0.01f) - at).Normalized().Orthogonal() * Width / 2f * Mathf.Lerp(1f, 0.32f, t);
            points[i * 2] = at + side;
            points[i * 2 + 1] = at - side;
            uvs[i * 2] = new Vector2(0.17f / Frames, t);
            uvs[i * 2 + 1] = new Vector2(0.83f / Frames, t);
            if (i < Points - 1)
                new[] { i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 1, i * 2 + 3, i * 2 + 2 }.CopyTo(indices, i * 6);
        }
        var colors = new Color[points.Length];
        Array.Fill(colors, Colors.White);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), indices, points, colors, uvs, null, null, Texture.GetRid());
    }
}
