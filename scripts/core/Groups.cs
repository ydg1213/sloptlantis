namespace Fisola;

/// <summary>노드 그룹 이름을 한곳에 모았다.</summary>
public static class Groups
{
    public const string Player = "player";
    public const string SavePoints = "save_points";
    /// <summary>플레이어가 부활하면 처음 상태로 돌아가는 것(적 등). IResettable을 구현한다.</summary>
    public const string Resettable = "resettable";
    /// <summary>에코 소나에 드러나는 것. IEchoRevealable을 구현한다.</summary>
    public const string EchoRevealable = "echo_revealable";
    public const string Zones = "zones";
    /// <summary>스킬 목록. ISkillBook을 구현한다.</summary>
    public const string SkillBook = "skill_book";
    /// <summary>상점 화면. IShopCounter를 구현한다.</summary>
    public const string ShopCounter = "shop_counter";
    /// <summary>구역 사이의 길(ZonePassage).</summary>
    public const string ZonePassages = "zone_passages";
    /// <summary>세이브에 진행도를 적는 것. IProgressHolder를 구현한다.</summary>
    public const string ProgressHolders = "progress_holders";
    /// <summary>탐험 기록. IAtlas를 구현한다.</summary>
    public const string Atlas = "atlas";
    /// <summary>탐험도에 넣는 수집요소(Pickup).</summary>
    public const string Collectibles = "collectibles";
    public const string BossRooms = "boss_rooms";
    /// <summary>조개 자석에 끌려오는 것.</summary>
    public const string Magnetic = "magnetic";
    /// <summary>화면 알림. INoticeBoard를 구현한다.</summary>
    public const string Notices = "notices";
    /// <summary>대사 상자. IDialogue를 구현한다.</summary>
    public const string Dialogue = "dialogue";
    /// <summary>배경 음악. IJukebox를 구현한다.</summary>
    public const string Jukebox = "jukebox";
    /// <summary>효과음. ISoundBoard를 구현한다.</summary>
    public const string SoundBoard = "sound_board";
}
