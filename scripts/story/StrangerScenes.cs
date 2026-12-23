using System.Linq;
using Godot;

namespace Fisola;

/// <summary>
/// 구역에 걸어서(또는 헤엄쳐서) 처음 들어온 순간 망토를 두른 사람을 불러내 말을 시킨다.
/// 말하는 동안 플레이어는 움직이지 않고 다치지 않으며 호흡도 줄지 않는다. 구역마다 한 번만 나온다.
/// </summary>
public partial class StrangerScenes : Node
{
    [Export] public PackedScene Stranger { get; set; }
    [Export] public string Speaker = "???";
    [Export] public StrangerTalk[] Talks { get; set; } = System.Array.Empty<StrangerTalk>();
    /// <summary>플레이어 옆에 설 자리를 찾아볼 거리들.</summary>
    [Export] public float[] Distances { get; set; } = { 62f, 50f, 76f, 40f };
    [Export] public Vector2 BodySize = new(18f, 60f);
    /// <summary>들어온 뒤 땅에 내려설 때까지 기다리는 최대 시간(초).</summary>
    [Export] public float LandingWait = 1.2f;

    private bool _wasCrossing;
    private ZoneArea _leaving;
    private bool _playing;
    private float _heading = 1f;
    private float _wait;
    private StrangerTalk _next;

    /// <summary>이미 만난 구역인지 적어 두는 이름표.</summary>
    public static string FlagOf(string zoneId) => $"{zoneId}/Stranger";

    public override void _PhysicsProcess(double delta)
    {
        if (_playing || GetTree().GetFirstNodeInGroup(Groups.Player) is not CharacterBody2D player || player is not ICrosser crosser)
            return;

        if (crosser.IsCrossing)
        {
            if (!_wasCrossing)
                _leaving = ZoneAt(player.GlobalPosition);
            _wasCrossing = true;
            if (Mathf.Abs(player.Velocity.X) > 1f)
                _heading = Mathf.Sign(player.Velocity.X);
            return;
        }
        if (_wasCrossing)
        {
            _wasCrossing = false;
            // 구역을 옮긴 것이 아니라 연출 때문에 멈춰 있었을 뿐이면 나타나지 않는다.
            if (ZoneAt(player.GlobalPosition) == _leaving)
                return;
            _next = TalkFor(player.GlobalPosition);
            _wait = LandingWait;
        }
        if (_next == null || player is not IMotionStatus status || status.IsDown)
            return;
        _wait -= (float)delta;
        if (status.IsGrounded || status.IsSwimming || _wait <= 0f)
            Play(player, crosser, status);
    }

    private ZoneArea ZoneAt(Vector2 at) => GetTree().GetNodesInGroup(Groups.Zones).OfType<ZoneArea>().FirstOrDefault(z => z.Bounds.HasPoint(at));

    private StrangerTalk TalkFor(Vector2 at)
    {
        var zone = ZoneAt(at);
        return zone == null || GameSession.HasFlag(FlagOf(zone.ZoneId)) ? null : Talks.FirstOrDefault(t => t.ZoneId == zone.ZoneId);
    }

    private void Play(CharacterBody2D player, ICrosser crosser, IMotionStatus status)
    {
        var talk = _next;
        _next = null;
        if (GetTree().GetFirstNodeInGroup(Groups.Dialogue) is not IDialogue dialogue)
            return;

        _playing = true;
        GameSession.Raise(FlagOf(talk.ZoneId));
        bool onFoot = status.IsGrounded && !status.IsSwimming;
        crosser.BeginCrossing();
        crosser.CarryTo(player.GlobalPosition, Vector2.Zero, onFoot);

        var (place, standing) = FindPlace(player, onFoot);
        var stranger = Stranger.Instantiate<CloakedStranger>();
        player.GetParent().AddChild(stranger);
        stranger.GlobalPosition = place;
        stranger.Appear(player.GlobalPosition.X >= place.X ? 1f : -1f, standing, () =>
            dialogue.Say(DialogueLine.Read(talk.Lines, Speaker), true, () =>
            {
                stranger.Leave(stranger.QueueFree);
                // 대사를 넘긴 그 입력으로 뛰거나 공격하지 않도록 잠깐 뒤에 풀어 준다.
                GetTree().CreateTimer(0.12, false, true).Timeout += () =>
                {
                    crosser.EndCrossing(Vector2.Zero);
                    _playing = false;
                };
            }));
    }

    /// <summary>막히지 않은 자리를 고른다. 딛고 설 땅이 있으면 그 위에, 없으면 떠 있게 한다.</summary>
    private (Vector2 Place, bool Standing) FindPlace(CharacterBody2D player, bool onFoot)
    {
        var space = player.GetWorld2D().DirectSpaceState;
        var origin = player.GlobalPosition;
        foreach (float distance in Distances)
        {
            foreach (float side in new[] { _heading, -_heading })
            {
                float x = origin.X + side * distance;
                if (onFoot && Floor(space, new Vector2(x, origin.Y)) is { } floor)
                {
                    var standing = new Vector2(x, floor - BodySize.Y / 2f);
                    if (IsFree(space, standing - new Vector2(0f, 2f)))
                        return (standing, true);
                }
                foreach (float lift in new[] { -14f, 0f, -34f, 20f })
                {
                    if (!onFoot && IsFree(space, new Vector2(x, origin.Y + lift)))
                        return (new Vector2(x, origin.Y + lift), false);
                }
            }
        }
        // 어디에도 들어맞지 않으면 벽에 겹치더라도 바로 옆 위에 띄운다.
        return (origin + new Vector2(_heading * 44f, -30f), false);
    }

    private static float? Floor(PhysicsDirectSpaceState2D space, Vector2 from)
    {
        var hit = space.IntersectRay(PhysicsRayQueryParameters2D.Create(from, from + new Vector2(0f, 44f), PhysicsLayers.World));
        return hit.Count > 0 ? hit["position"].AsVector2().Y : null;
    }

    private bool IsFree(PhysicsDirectSpaceState2D space, Vector2 center) => space.IntersectShape(new PhysicsShapeQueryParameters2D
    {
        Shape = new RectangleShape2D { Size = BodySize - Vector2.One * 4f },
        Transform = new Transform2D(0f, center),
        CollisionMask = PhysicsLayers.World,
    }, 1).Count == 0;
}
