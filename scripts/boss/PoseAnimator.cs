using Godot;

namespace Fisola;

/// <summary>
/// 자세가 바뀔 때 중간 장면을 먼저 재생해 부드럽게 잇는다. "가>나" 동작이 있으면 가에서 나로 갈 때 쓰고,
/// 거꾸로인 "나>가"만 있으면 뒤로 돌려 쓴다. 둘 다 없으면 바로 바뀐다.
/// </summary>
public sealed class PoseAnimator
{
    private readonly AnimatedSprite2D _sprite;
    private readonly StringName _moving;
    private readonly StringName _standing;
    private StringName _pose = "";
    private bool _bridging;

    /// <summary>moving과 standing은 같은 자세에서 출발하는 것으로 본다(걷다가도, 서 있다가도 같은 중간 장면을 쓴다).</summary>
    public PoseAnimator(AnimatedSprite2D sprite, StringName moving = null, StringName standing = null)
    {
        _sprite = sprite;
        _moving = moving ?? "";
        _standing = standing ?? "";
    }

    /// <summary>중간 장면이 아니라 자세 자체를 보여 주는 중인지.</summary>
    public bool Settled => !_bridging;

    public void Show(StringName pose, float speed = 1f)
    {
        if (pose != _pose)
        {
            var from = _pose;
            _pose = pose;
            _bridging = Bridge(Key(from), Key(pose));
        }
        if (_bridging && _sprite.IsPlaying())
            return;
        _bridging = false;
        _sprite.SpeedScale = speed;
        if (_sprite.Animation != pose)
            _sprite.Play(pose);
        else if (!_sprite.IsPlaying() && _sprite.SpriteFrames.GetAnimationLoopMode(pose) != SpriteFrames.LoopMode.None)
            _sprite.Play(pose);
    }

    /// <summary>동작 하나를 끝까지 한 번 보여 준 뒤 next로 이어 간다(돌아서기, 착지).</summary>
    public void ShowOnce(StringName motion, StringName next)
    {
        _pose = next;
        _bridging = true;
        _sprite.SpeedScale = 1f;
        _sprite.Stop();
        _sprite.Play(motion);
    }

    /// <summary>그림 묶음이 바뀌었거나 처음부터 다시 보여 줄 때 부른다.</summary>
    public void Reset()
    {
        _pose = "";
        _bridging = false;
    }

    private string Key(StringName pose) => pose == _moving && !_standing.IsEmpty ? _standing : pose;

    private bool Bridge(string from, string to)
    {
        if (from == "" || from == to)
            return false;
        _sprite.SpeedScale = 1f;
        if (_sprite.SpriteFrames.HasAnimation($"{from}>{to}"))
            _sprite.Play($"{from}>{to}");
        else if (_sprite.SpriteFrames.HasAnimation($"{to}>{from}"))
            _sprite.PlayBackwards($"{to}>{from}");
        else
            return false;
        return true;
    }
}
