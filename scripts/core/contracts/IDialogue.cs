using System;

namespace Fisola;

/// <summary>화면 아래에 대사를 보여 주는 곳.</summary>
public interface IDialogue
{
    /// <summary>
    /// 대사를 차례로 보여 주고 끝나면 finished를 부른다. waitForKey가 false면 시간이 지나면 저절로 넘어간다.
    /// lineShown은 대사가 하나 나올 때마다 그 번호(0부터)를 받는다.
    /// </summary>
    void Say(DialogueLine[] lines, bool waitForKey, Action finished, Action<int> lineShown = null);
    /// <summary>하던 말을 그만둔다. finished는 부르지 않는다.</summary>
    void Hush();
}
