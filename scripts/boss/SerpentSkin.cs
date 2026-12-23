using System;
using Godot;

namespace Fisola;

/// <summary>
/// 바다뱀의 몸통을 등뼈를 따라 하나로 이어진 띠로 그린다. 몸을 뒤집을 때는 원통이 구르듯 등을 보이며 넘어간다.
/// 그림들은 오른쪽(머리 쪽)을 본다. 전역 좌표로 그리므로 TopLevel로 쓴다.
/// </summary>
public partial class SerpentSkin : Node2D
{
    /// <summary>비늘 그림. 위 절반은 뒤집힌 몸, 아래 절반은 바로 선 몸이고 가운데에서 등끼리 맞닿는다.</summary>
    [Export] public Texture2D Skin { get; set; }
    [Export] public Texture2D Fins { get; set; }
    [Export] public Texture2D Tail { get; set; }
    /// <summary>그림 한 픽셀의 크기.</summary>
    [Export] public float PixelSize = 0.56f;
    [Export] public float Radius = 9.6f;
    [Export] public float NeckRadius = 8.4f;
    [Export] public float TailRadius = 5.2f;
    [Export] public float FinStart = 34f;
    [Export] public float FinSpacing = 54f;
    [Export] public float OutlineWidth = 1.1f;
    [Export] public Color OutlineColor = new(0.1f, 0.05f, 0.16f);

    private Vector2[] _spine = Array.Empty<Vector2>();
    private Vector2[] _sides = Array.Empty<Vector2>();
    private float[] _rolls = Array.Empty<float>();
    private float _step;

    public override void _Ready()
    {
        TopLevel = true;
        TextureRepeat = TextureRepeatEnum.Enabled;
    }

    /// <summary>spine은 머리에서 꼬리로 step 간격으로 놓인 점, rolls는 각 점이 구른 정도(1 바로, -1 뒤집힘)다.</summary>
    public void Shape(Vector2[] spine, float[] rolls, float step)
    {
        _spine = spine;
        _rolls = rolls;
        _step = step;
        _sides = new Vector2[spine.Length];
        for (int i = 0; i < spine.Length; i++)
        {
            var along = spine[Math.Max(i - 1, 0)] - spine[Math.Min(i + 1, spine.Length - 1)];
            _sides[i] = along.Normalized().Orthogonal();
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_spine.Length < 4)
            return;
        float tailLength = Tail == null ? 0f : Tail.GetWidth() * PixelSize;
        int last = _spine.Length - 1;
        // 꼬리 그림이 없으면 끝까지 몸통이다.
        int tailFrom = Math.Max(1, last - Mathf.RoundToInt(tailLength / _step));
        if (Fins != null)
            DrawFins(tailFrom);
        // 윤곽선, 비늘, 꼬리지느러미 순서로 겹친다.
        Ribbon(0, tailFrom, null, OutlineColor, i => (RadiusAt(i, tailFrom) + OutlineWidth, -RadiusAt(i, tailFrom) - OutlineWidth), _ => (0f, 0f, 0f));
        float length = Skin.GetWidth() * PixelSize;
        Ribbon(0, tailFrom, Skin, Colors.White, i => (RadiusAt(i, tailFrom), -RadiusAt(i, tailFrom)), i =>
        {
            float top = 0.25f * (1f + _rolls[i]);
            return (-i * _step / length, top, top + 0.5f);
        });
        if (Tail == null)
            return;
        float half = Tail.GetHeight() * PixelSize / 2f;
        Ribbon(Math.Max(0, tailFrom - 1), last, Tail, Colors.White, _ => (half, -half), i =>
        {
            float u = Mathf.Lerp(1f, 0.01f, (i - tailFrom + 1) / (float)(last - tailFrom + 1));
            return _rolls[i] >= 0f ? (u, 0f, 1f) : (u, 1f, 0f);
        });
    }

    private float RadiusAt(int i, int tailFrom)
    {
        float t = i / (float)tailFrom;
        return t < 0.2f ? Mathf.Lerp(NeckRadius, Radius, Mathf.SmoothStep(0f, 1f, t / 0.2f))
            : Mathf.Lerp(Radius, TailRadius, Mathf.SmoothStep(0.45f, 1f, t));
    }

    private void DrawFins(int tailFrom)
    {
        float wide = Fins.GetWidth() * PixelSize;
        float tall = Fins.GetHeight() * PixelSize;
        for (float at = FinStart; at + wide < tailFrom * _step; at += FinSpacing)
        {
            int from = Mathf.FloorToInt(at / _step);
            int to = Mathf.CeilToInt((at + wide) / _step);
            float start = from * _step;
            float size = Mathf.Lerp(1f, 0.65f, from / (float)tailFrom);
            Ribbon(from, to, Fins, Colors.White, i =>
            {
                // 밑동은 몸통 뒤에 조금 숨기고, 구르는 동안에는 짧아 보인다.
                float root = (RadiusAt(i, tailFrom) - 2.5f) * _rolls[i];
                return (root + tall * size * _rolls[i], root);
            }, i => (1f - Mathf.Clamp((i * _step - start) / ((to - from) * _step), 0f, 1f), 0f, 1f));
        }
    }

    /// <summary>등뼈의 한 구간을 따라 띠를 그린다. edges는 양쪽 가장자리까지의 거리, map은 (길이, 위, 아래) 그림 좌표다.</summary>
    private void Ribbon(int from, int to, Texture2D texture, Color color, Func<int, (float Upper, float Lower)> edges, Func<int, (float U, float Top, float Bottom)> map)
    {
        int count = to - from + 1;
        if (count < 2)
            return;
        var points = new Vector2[count * 2];
        var uvs = new Vector2[count * 2];
        var colors = new Color[count * 2];
        var indices = new int[(count - 1) * 6];
        for (int k = 0; k < count; k++)
        {
            int i = from + k;
            var (upper, lower) = edges(i);
            var (u, top, bottom) = map(i);
            points[k * 2] = _spine[i] + _sides[i] * upper;
            points[k * 2 + 1] = _spine[i] + _sides[i] * lower;
            uvs[k * 2] = new Vector2(u, top);
            uvs[k * 2 + 1] = new Vector2(u, bottom);
            colors[k * 2] = colors[k * 2 + 1] = color;
            if (k == count - 1)
                break;
            int[] quad = { k * 2, k * 2 + 1, k * 2 + 2, k * 2 + 1, k * 2 + 3, k * 2 + 2 };
            quad.CopyTo(indices, k * 6);
        }
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), indices, points, colors, uvs, null, null, texture?.GetRid() ?? default);
    }
}
