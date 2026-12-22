using System.Diagnostics;

namespace SkyCatcher;

/// <summary>
/// 核心游戏引擎：控制掉落物生成、物理下落、玩家移动、冻结与碰撞结算
/// </summary>
public sealed class GameEngine
{
    private readonly Renderer _renderer;
    private readonly HighScoreStore _highScores;
    private readonly Random _rng = new();

    public GameEngine(Renderer renderer, HighScoreStore highScores)
    {
        _renderer = renderer;
        _highScores = highScores;
    }

    public GameSummary Run(Difficulty difficulty, bool soundEnabled)
    {
        var config = DifficultyConfig.Get(difficulty);
        var items = new List<FallingItem>(32);

        var playerCol = Renderer.Columns / 2;
        var lives = config.StartingLives;
        var score = 0;
        var coins = 0;
        var gems = 0;
        var potions = 0;
        var bombsHit = 0;
        var snowflakesHit = 0;

        var elapsed = 0.0;
        var spawnTimer = 0.35;
        var freezeRemaining = 0.0;
        var hitFlashRemaining = 0.0;
        var isPaused = false;
        var returnedToMenu = false;

        var banner = new FeedbackBanner
        {
            Text = "🚀 游戏开始！快接住天上掉下来的宝藏吧！",
            Color = ConsoleColor.Green,
            RemainingSeconds = 2.0
        };

        _renderer.Clear();

        var stopwatch = Stopwatch.StartNew();
        var lastTime = stopwatch.Elapsed.TotalSeconds;
        var bestBefore = _highScores.BestScore;

        const double targetFrameTime = 1.0 / 30.0;

        while (lives > 0)
        {
            var now = stopwatch.Elapsed.TotalSeconds;
            var dt = Math.Clamp(now - lastTime, 0.0, 0.1);
            lastTime = now;

            // 读取所有待处理按键
            while (Console.KeyAvailable)
            {
                var key = Console.ReadKey(intercept: true).Key;
                switch (key)
                {
                    case ConsoleKey.Q or ConsoleKey.Escape:
                        returnedToMenu = true;
                        break;

                    case ConsoleKey.P or ConsoleKey.Spacebar:
                        isPaused = !isPaused;
                        break;

                    case ConsoleKey.LeftArrow or ConsoleKey.A:
                        if (!isPaused && freezeRemaining <= 0)
                            playerCol = Math.Max(0, playerCol - 1);
                        break;

                    case ConsoleKey.RightArrow or ConsoleKey.D:
                        if (!isPaused && freezeRemaining <= 0)
                            playerCol = Math.Min(Renderer.Columns - 1, playerCol + 1);
                        break;
                }

                if (returnedToMenu)
                    break;
            }

            if (returnedToMenu)
                break;

            if (!isPaused)
            {
                elapsed += dt;

                if (freezeRemaining > 0)
                    freezeRemaining = Math.Max(0, freezeRemaining - dt);

                if (hitFlashRemaining > 0)
                    hitFlashRemaining = Math.Max(0, hitFlashRemaining - dt);

                if (banner.RemainingSeconds > 0)
                    banner.RemainingSeconds = Math.Max(0, banner.RemainingSeconds - dt);

                // 难度随时间平滑提升（约 90 秒达到峰值）
                var ramp = Math.Clamp(elapsed / 90.0, 0.0, 1.0);
                var spawnInterval = Lerp(config.BaseSpawnInterval, config.MinSpawnInterval, ramp);
                var baseFallSpeed = Lerp(config.BaseFallSpeed, config.MaxFallSpeed, ramp);

                // 生成新的掉落物
                spawnTimer -= dt;
                if (spawnTimer <= 0)
                {
                    spawnTimer = spawnInterval * (0.78 + _rng.NextDouble() * 0.44);
                    SpawnItem(items, config, baseFallSpeed);
                }

                // 更新物体位置与碰撞判定
                var playerRow = Renderer.Rows - 1;
                for (var i = items.Count - 1; i >= 0; i--)
                {
                    var item = items[i];
                    item.Row += item.Speed * dt;

                    // 是否到达地面玩家所在行
                    if (item.Column == playerCol && item.Row >= playerRow - 0.15 && item.Row < playerRow + 0.95)
                    {
                        HandlePickup(
                            item.Type,
                            config,
                            ref score,
                            ref lives,
                            ref coins,
                            ref gems,
                            ref potions,
                            ref bombsHit,
                            ref snowflakesHit,
                            ref freezeRemaining,
                            ref hitFlashRemaining,
                            banner,
                            soundEnabled);

                        items.RemoveAt(i);
                        continue;
                    }

                    // 落入地面后消失
                    if (item.Row >= Renderer.Rows)
                    {
                        items.RemoveAt(i);
                    }
                }
            }

            _renderer.RenderGameFrame(
                config,
                score,
                bestBefore,
                lives,
                config.MaxLives,
                coins,
                gems,
                elapsed,
                playerCol,
                freezeRemaining,
                hitFlashRemaining,
                isPaused,
                items,
                banner);

            var frameElapsed = stopwatch.Elapsed.TotalSeconds - now;
            var sleepMs = (int)((targetFrameTime - frameElapsed) * 1000);
            if (sleepMs > 0)
                Thread.Sleep(sleepMs);
        }

        var isNewRecord = false;
        var draftSummary = new GameSummary(
            score,
            coins,
            gems,
            potions,
            bombsHit,
            snowflakesHit,
            elapsed,
            difficulty,
            IsNewRecord: false,
            ReturnedToMenu: returnedToMenu);

        if (!returnedToMenu && score > 0)
        {
            isNewRecord = _highScores.Record(draftSummary);
        }

        return draftSummary with { IsNewRecord = isNewRecord };
    }

    private void SpawnItem(List<FallingItem> items, DifficultyConfig config, double baseFallSpeed)
    {
        var type = RollItemType(config.Level);
        var column = _rng.Next(0, Renderer.Columns);

        // 稍微避免同一帧顶部完全重叠
        if (items.Any(i => i.Row < 1.2 && i.Column == column))
            column = (column + _rng.Next(1, Renderer.Columns)) % Renderer.Columns;

        var speedFactor = type switch
        {
            ItemType.Gem       => 1.18, // 宝石稍快更有挑战
            ItemType.Bomb      => 1.05,
            ItemType.Snowflake => 0.88, // 雪花飘得稍慢
            ItemType.Potion    => 0.92,
            _                  => 1.0
        };

        var speed = baseFallSpeed * speedFactor * (0.9 + _rng.NextDouble() * 0.22);
        items.Add(new FallingItem(type, column, row: 0.0, speed));
    }

    private ItemType RollItemType(Difficulty difficulty)
    {
        var roll = _rng.Next(100);
        return difficulty switch
        {
            Difficulty.Easy => roll switch
            {
                < 45 => ItemType.Coin,
                < 58 => ItemType.Gem,
                < 78 => ItemType.Bomb,
                < 90 => ItemType.Potion,
                _    => ItemType.Snowflake
            },
            Difficulty.Hard => roll switch
            {
                < 36 => ItemType.Coin,
                < 50 => ItemType.Gem,
                < 82 => ItemType.Bomb,
                < 90 => ItemType.Potion,
                _    => ItemType.Snowflake
            },
            _ => roll switch
            {
                < 42 => ItemType.Coin,
                < 54 => ItemType.Gem,
                < 80 => ItemType.Bomb,
                < 90 => ItemType.Potion,
                _    => ItemType.Snowflake
            }
        };
    }

    private static void HandlePickup(
        ItemType type,
        DifficultyConfig config,
        ref int score,
        ref int lives,
        ref int coins,
        ref int gems,
        ref int potions,
        ref int bombsHit,
        ref int snowflakesHit,
        ref double freezeRemaining,
        ref double hitFlashRemaining,
        FeedbackBanner banner,
        bool soundEnabled)
    {
        switch (type)
        {
            case ItemType.Coin:
            {
                var pts = (int)Math.Round(ItemCatalog.GetBasePoints(type) * config.ScoreMultiplier);
                score += pts;
                coins++;
                banner.Text = $"💰 捡到金币！ +{pts} 分";
                banner.Color = ConsoleColor.Yellow;
                banner.RemainingSeconds = 1.2;
                PlayToneAsync(soundEnabled, 880, 60);
                break;
            }
            case ItemType.Gem:
            {
                var pts = (int)Math.Round(ItemCatalog.GetBasePoints(type) * config.ScoreMultiplier);
                score += pts;
                gems++;
                banner.Text = $"💎 哇！稀有宝石！ +{pts} 分";
                banner.Color = ConsoleColor.Magenta;
                banner.RemainingSeconds = 1.5;
                PlayToneAsync(soundEnabled, 1240, 90);
                break;
            }
            case ItemType.Bomb:
            {
                lives = Math.Max(0, lives - 1);
                bombsHit++;
                hitFlashRemaining = 0.4;
                banner.Text = $"💣 砰！撞到炸弹！ 生命 -1（剩余 {lives}）";
                banner.Color = ConsoleColor.Red;
                banner.RemainingSeconds = 1.6;
                PlayToneAsync(soundEnabled, 220, 140);
                break;
            }
            case ItemType.Potion:
            {
                potions++;
                if (lives < config.MaxLives)
                {
                    lives++;
                    banner.Text = $"💊 拾取药品！ 生命 +1（当前 {lives}）";
                }
                else
                {
                    var bonus = (int)Math.Round(25 * config.ScoreMultiplier);
                    score += bonus;
                    banner.Text = $"💊 生命已满！转化为奖励 +{bonus} 分";
                }
                banner.Color = ConsoleColor.Green;
                banner.RemainingSeconds = 1.5;
                PlayToneAsync(soundEnabled, 660, 100);
                break;
            }
            case ItemType.Snowflake:
            {
                snowflakesHit++;
                freezeRemaining = config.FreezeDuration;
                banner.Text = $"❄️ 糟糕！被雪花冻结 {config.FreezeDuration:F1} 秒！";
                banner.Color = ConsoleColor.Cyan;
                banner.RemainingSeconds = 1.8;
                PlayToneAsync(soundEnabled, 440, 120);
                break;
            }
        }
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    private static void PlayToneAsync(bool enabled, int frequency, int durationMs)
    {
        if (!enabled || !OperatingSystem.IsWindows())
            return;

        _ = Task.Run(() =>
        {
            if (!OperatingSystem.IsWindows())
                return;

            try
            {
                Console.Beep(frequency, durationMs);
            }
            catch
            {
                // 无声卡或权限受限时静默忽略
            }
        });
    }
}
