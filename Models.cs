namespace SkyCatcher;

/// <summary>
/// 掉落物品类型
/// </summary>
public enum ItemType
{
    Coin,       // 金币：+10分
    Gem,        // 宝石：+50分
    Bomb,       // 炸弹：生命值 -1
    Potion,     // 药品：生命值 +1
    Snowflake   // 雪花：冻结玩家一段时间
}

/// <summary>
/// 游戏难度枚举
/// </summary>
public enum Difficulty
{
    Easy,
    Normal,
    Hard
}

/// <summary>
/// 游戏菜单选项（游戏目录）
/// </summary>
public enum MenuAction
{
    StartGame,
    Difficulty,
    ItemGuide,
    HighScores,
    Exit
}

/// <summary>
/// 难度配置参数
/// </summary>
public sealed record DifficultyConfig(
    Difficulty Level,
    string Name,
    string Emoji,
    int StartingLives,
    int MaxLives,
    double BaseSpawnInterval,
    double MinSpawnInterval,
    double BaseFallSpeed,
    double MaxFallSpeed,
    double FreezeDuration,
    double ScoreMultiplier
)
{
    public static readonly DifficultyConfig[] Presets =
    [
        new(
            Difficulty.Easy,
            "轻松模式",
            "🌱",
            StartingLives: 5,
            MaxLives: 7,
            BaseSpawnInterval: 0.72,
            MinSpawnInterval: 0.32,
            BaseFallSpeed: 6.0,
            MaxFallSpeed: 12.5,
            FreezeDuration: 2.0,
            ScoreMultiplier: 1.0
        ),
        new(
            Difficulty.Normal,
            "普通模式",
            "⚔️",
            StartingLives: 3,
            MaxLives: 5,
            BaseSpawnInterval: 0.56,
            MinSpawnInterval: 0.22,
            BaseFallSpeed: 8.5,
            MaxFallSpeed: 17.5,
            FreezeDuration: 2.6,
            ScoreMultiplier: 1.25
        ),
        new(
            Difficulty.Hard,
            "困难模式",
            "🔥",
            StartingLives: 3,
            MaxLives: 4,
            BaseSpawnInterval: 0.42,
            MinSpawnInterval: 0.15,
            BaseFallSpeed: 11.0,
            MaxFallSpeed: 23.0,
            FreezeDuration: 3.2,
            ScoreMultiplier: 1.6
        )
    ];

    public static DifficultyConfig Get(Difficulty level) =>
        Presets.First(p => p.Level == level);
}

/// <summary>
/// 物品元数据定义（Emoji、名称、分值/效果、权重）
/// </summary>
public static class ItemCatalog
{
    public static string GetEmoji(ItemType type) => type switch
    {
        ItemType.Coin      => "💰",
        ItemType.Gem       => "💎",
        ItemType.Bomb      => "💣",
        ItemType.Potion    => "💊",
        ItemType.Snowflake => "❄️",
        _ => "❓"
    };

    public static string GetName(ItemType type) => type switch
    {
        ItemType.Coin      => "金币",
        ItemType.Gem       => "宝石",
        ItemType.Bomb      => "炸弹",
        ItemType.Potion    => "药品",
        ItemType.Snowflake => "雪花",
        _ => "未知"
    };

    public static string GetEffect(ItemType type) => type switch
    {
        ItemType.Coin      => "积分 +10（受难度加成）",
        ItemType.Gem       => "积分 +50（稀有高分）",
        ItemType.Bomb      => "生命值 -1（必须躲避）",
        ItemType.Potion    => "生命值 +1（未满时生效）",
        ItemType.Snowflake => "冻结玩家数秒（无法移动）",
        _ => ""
    };

    public static int GetBasePoints(ItemType type) => type switch
    {
        ItemType.Coin => 10,
        ItemType.Gem  => 50,
        _ => 0
    };
}

/// <summary>
/// 天上掉落的物体
/// </summary>
public sealed class FallingItem
{
    public ItemType Type { get; }
    public int Column { get; }
    public double Row { get; set; }
    public double Speed { get; }

    public int GridRow => (int)Math.Floor(Row);

    public FallingItem(ItemType type, int column, double row, double speed)
    {
        Type = type;
        Column = column;
        Row = row;
        Speed = speed;
    }
}

/// <summary>
/// 玩家拾取/受击时的短暂提示消息
/// </summary>
public sealed class FeedbackBanner
{
    public string Text { get; set; } = "";
    public ConsoleColor Color { get; set; } = ConsoleColor.White;
    public double RemainingSeconds { get; set; }
}

/// <summary>
/// 单局游戏结算数据
/// </summary>
public sealed record GameSummary(
    int Score,
    int CoinsCollected,
    int GemsCollected,
    int PotionsCollected,
    int BombsHit,
    int SnowflakesHit,
    double SurvivedSeconds,
    Difficulty Difficulty,
    bool IsNewRecord,
    bool ReturnedToMenu
);

/// <summary>
/// 排行榜记录
/// </summary>
public sealed class HighScoreEntry
{
    public int Score { get; set; }
    public Difficulty Difficulty { get; set; }
    public int Coins { get; set; }
    public int Gems { get; set; }
    public int SurvivedSeconds { get; set; }
    public string PlayedAt { get; set; } = "";
}
