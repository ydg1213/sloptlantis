using System.Collections.Generic;

namespace Fisola;

/// <summary>세이브를 보관하는 곳. 파일이 아닌 다른 보관 방식으로 바꿀 때는 이것만 새로 구현한다.</summary>
public interface ISaveStore
{
    /// <summary>모든 세이브를 최근에 저장한 순서로 돌려준다.</summary>
    IReadOnlyList<SaveData> List();
    /// <summary>비어 있는 새 세이브를 만들어 보관하고 돌려준다. 만들지 못하면 null.</summary>
    SaveData Create();
    /// <summary>저장에 성공하면 true.</summary>
    bool Write(SaveData data);
}
