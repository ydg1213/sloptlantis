using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Fisola;

/// <summary>스킬 노드와 그 사이를 잇는 선을 그리고, 마우스와 방향 입력으로 하나를 고르게 한다. 찍는 일은 하지 않는다.</summary>
public partial class SkillBoard : Control
{
    /// <summary>노드 틀. 잠김, 찍을 수 있음, 찍음 순서로 가로로 늘어서 있다.</summary>
    [Export] public Texture2D MainFrames { get; set; }
    [Export] public Texture2D SmallFrames { get; set; }
    [Export] public Color LockedLine = new(0.24f, 0.3f, 0.42f);
    [Export] public Color LearnedLine = new(0.45f, 0.9f, 1f);
    [Export] public float MainIconSize = 26f;
    [Export] public float SmallIconSize = 12f;

    private ISkillBook _book;
    private float _time;

    public event Action<Skill> Picked;
    public event Action<Skill> SelectionChanged;

    public Skill Selected { get; private set; }

    public void Show(ISkillBook book)
    {
        _book = book;
        Select(Selected ?? book.Skills.FirstOrDefault());
    }

    public void Select(Skill skill)
    {
        Selected = skill;
        SelectionChanged?.Invoke(skill);
        QueueRedraw();
    }

    /// <summary>방향에 가장 잘 맞는 이웃 노드로 옮긴다.</summary>
    public void Move(Vector2 direction)
    {
        if (Selected == null)
            return;
        var from = Selected.Place;
        var next = _book.Skills.Where(skill => skill != Selected && (skill.Place - from).Normalized().Dot(direction) > 0.55f)
            .OrderBy(skill => (skill.Place - from).Length() * (1f + 4f * (1f - (skill.Place - from).Normalized().Dot(direction)))).FirstOrDefault();
        if (next != null)
            Select(next);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (_book == null || @event is not InputEventMouse mouse)
            return;
        var under = _book.Skills.FirstOrDefault(skill => PointOf(skill).DistanceTo(mouse.Position) <= RadiusOf(skill));
        if (under == null)
            return;
        if (under != Selected)
            Select(under);
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            Picked?.Invoke(under);
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
            return;
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_book == null)
            return;
        var byName = _book.Skills.ToDictionary(skill => skill.Name.ToString());
        foreach (var skill in _book.Skills)
        {
            string before = skill.Requires.IsEmpty ? skill.DrawnAfter : skill.Requires;
            if (before.Length > 0 && byName.TryGetValue(before, out var from))
                Link(from, skill);
        }
        foreach (var skill in _book.Skills)
            DrawSkill(skill);
    }

    private void Link(Skill from, Skill to)
    {
        bool lit = from.Learned && to.Learned;
        float width = to.IsMain ? 4f : 2f;
        DrawLine(PointOf(from), PointOf(to), new Color(0.03f, 0.05f, 0.1f), width + 2f);
        DrawLine(PointOf(from), PointOf(to), lit ? LearnedLine : LockedLine, width);
    }

    private void DrawSkill(Skill skill)
    {
        var frames = skill.IsMain ? MainFrames : SmallFrames;
        var size = new Vector2(frames.GetWidth() / 3f, frames.GetHeight());
        bool open = !skill.Learned && _book.Obstacle(skill).Length == 0;
        int state = skill.Learned ? 2 : open ? 1 : 0;
        var at = PointOf(skill);
        if (skill == Selected)
            DrawCircle(at, size.X / 2f + 3f + Mathf.Sin(_time * 6f), new Color(1f, 0.95f, 0.65f, 0.55f));
        DrawTextureRectRegion(frames, new Rect2((at - size / 2f).Round(), size), new Rect2(size.X * state, 0f, size));
        if (skill.Icon == null)
            return;
        var icon = Vector2.One * (skill.IsMain ? MainIconSize : SmallIconSize);
        float shade = skill.Learned ? 1f : open ? 0.85f : 0.42f;
        DrawTextureRect(skill.Icon, new Rect2((at - icon / 2f).Round(), icon), false, new Color(shade, shade, shade));
    }

    private Vector2 PointOf(Skill skill) => Size / 2f + skill.Place;

    private float RadiusOf(Skill skill) => (skill.IsMain ? MainFrames : SmallFrames).GetHeight() / 2f + 1f;
}
