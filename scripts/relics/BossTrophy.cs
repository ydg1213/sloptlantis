using Godot;

namespace Fisola;

/// <summary>
/// 보스를 쓰러뜨리면 나타나는 보스 수집품. 보상(Reward)은 따로 놓인 Pickup이고, 여기서는 숨겼다가 드러내기만 한다.
/// 이미 쓰러뜨린 방이면 처음부터 놓여 있으므로, 줍지 않고 나갔다 와도 사라지지 않는다.
/// </summary>
public partial class BossTrophy : Node2D
{
    [Export] public BossRoom Room { get; set; }
    [Export] public Pickup Reward { get; set; }
    /// <summary>보스가 쓰러지고 나타날 때까지(초).</summary>
    [Export] public float Delay = 2.2f;
    [Export] public Color Color = new(1f, 0.85f, 0.45f);

    public override void _Ready()
    {
        if (Reward == null || Reward.IsTaken || Room.IsCleared)
            return;
        Reward.Seal();
        GameSession.FlagRaised += OnFlagRaised;
    }

    public override void _ExitTree() => GameSession.FlagRaised -= OnFlagRaised;

    private void OnFlagRaised()
    {
        if (!Room.IsCleared)
            return;
        GameSession.FlagRaised -= OnFlagRaised;
        GetTree().CreateTimer(Delay, false).Timeout += Reveal;
    }

    private void Reveal()
    {
        if (!IsInstanceValid(Reward))
            return;
        Reward.Unseal();
        EffectArt.Leave(Reward, "ring_body", Reward.GlobalPosition, Color, 0.6f);
        Splash.Burst(Reward, Vector2.Up, 30, 90f, Color, gravity: 60f, spread: 90f);
    }
}
