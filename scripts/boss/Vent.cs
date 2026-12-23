using System;
using Godot;

namespace Fisola;

/// <summary>
/// 관벌레가 드나드는 열수공과 그 위에 매달린 바위. 바위를 때리면 떨어져 구멍을 한동안 막는다. 노드 위치가 바닥이다.
/// </summary>
public partial class Vent : StaticBody2D, IDamageable
{
    private enum Rock { Hanging, Falling, Blocking, Gone }

    [Export] public Texture2D VentArt { get; set; }
    [Export] public Texture2D RockArt { get; set; }
    [Export] public float ArtScale = 0.4f;
    /// <summary>바닥에서 구멍 입구까지, 매달린 바위의 가운데까지의 높이.</summary>
    [Export] public float MouthHeight = 30f;
    [Export] public float RockHeight = 138f;
    /// <summary>바위가 매달린 줄이 시작되는 높이(천장).</summary>
    [Export] public float CeilingHeight = 192f;
    [Export] public float BlockTime = 7f;
    [Export] public float RegrowTime = 6f;

    /// <summary>떨어진 바위가 입구를 막는 순간 부른다.</summary>
    public event Action<Vent> Plugged;

    public Vector2 Mouth => GlobalPosition + new Vector2(0f, -MouthHeight);
    public bool Blocked => _rock == Rock.Blocking;
    /// <summary>안에서 무언가 꿈틀거리는 정도(0~1). 거품이 새어 나온다.</summary>
    public float Stirring { get; set; }

    private CollisionShape2D _shape;
    private Rock _rock;
    private float _elapsed;
    private float _height;
    private float _speed;
    private float _bubble;

    public override void _Ready()
    {
        ZIndex = 3;
        CollisionMask = 0;
        _shape = new CollisionShape2D { Shape = new CircleShape2D { Radius = 17f } };
        AddChild(_shape);
        Restore();
    }

    /// <summary>바위를 다시 매단다.</summary>
    public void Restore()
    {
        Stirring = 0f;
        Enter(Rock.Hanging);
        _height = RockHeight;
    }

    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (_rock != Rock.Hanging)
            return false;
        Enter(Rock.Falling);
        _speed = 0f;
        Splash.Burst(this, Vector2.Up, 12, 90f, new Color(0.8f, 0.5f, 0.3f), 0f, 160f, 120f, GlobalPosition + new Vector2(0f, -_height));
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _elapsed += dt;
        switch (_rock)
        {
            case Rock.Falling:
                _speed += 520f * dt;
                _height -= _speed * dt;
                if (_height <= MouthHeight + 6f)
                {
                    _height = MouthHeight + 6f;
                    Enter(Rock.Blocking);
                    Splash.Burst(this, Vector2.Up, 24, 130f, new Color(0.8f, 0.6f, 0.45f), 0f, 160f, 90f, Mouth);
                    Plugged?.Invoke(this);
                }
                break;
            case Rock.Blocking when _elapsed > BlockTime:
                Splash.Burst(this, Vector2.Up, 24, 150f, new Color(0.6f, 0.45f, 0.4f), 0f, 200f, 120f, Mouth);
                Enter(Rock.Gone);
                break;
            case Rock.Gone when _elapsed > RegrowTime:
                _height = RockHeight;
                Enter(Rock.Hanging);
                break;
        }
        _bubble += dt * (0.8f + Stirring * 9f);
        if (_bubble > 1f && !Blocked)
        {
            _bubble = 0f;
            Splash.Burst(this, Vector2.Up, Stirring > 0f ? 5 : 1, 50f, new Color(0.9f, 0.95f, 1f, 0.8f), 0f, -90f, 30f, Mouth);
        }
        QueueRedraw();
    }

    private void Enter(Rock rock)
    {
        _rock = rock;
        _elapsed = 0f;
        _shape.Position = new Vector2(0f, -RockHeight);
        SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, rock == Rock.Hanging ? PhysicsLayers.Enemy : 0u);
    }

    public override void _Draw()
    {
        float shake = Stirring > 0f ? Mathf.Round(Mathf.Sin(_elapsed * 60f) * Stirring * 1.5f) : 0f;
        if (_rock != Rock.Gone)
            DrawRock();
        var size = VentArt.GetSize() * ArtScale;
        DrawTextureRect(VentArt, new Rect2(-size.X / 2f + shake, -size.Y + 3f, size.X, size.Y), false);
    }

    private void DrawRock()
    {
        var size = RockArt.GetSize() * ArtScale;
        float alpha = _rock == Rock.Hanging ? Mathf.Min(1f, _elapsed * 2f) : 1f;
        if (_rock == Rock.Hanging)
        {
            // 천장에서 내려온 마른 줄기
            for (float y = -CeilingHeight; y < -_height; y += 4f)
            {
                float x = Mathf.Round(Mathf.Sin(y * 0.12f) * 2f);
                DrawRect(new Rect2(x - 2f, y, 4f, 4f), new Color(0.12f, 0.08f, 0.18f, alpha));
                DrawRect(new Rect2(x - 1f, y, 2f, 4f), new Color(0.55f, 0.36f, 0.3f, alpha));
            }
        }
        DrawTextureRect(RockArt, new Rect2(-size.X / 2f, -_height - size.Y / 2f, size.X, size.Y), false, new Color(1f, 1f, 1f, alpha));
    }
}
