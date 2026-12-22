namespace SkyCatcher;

/// <summary>
/// 游戏目录（主菜单）与子界面控制器
/// </summary>
public sealed class MenuController
{
    private readonly Renderer _renderer;
    private readonly HighScoreStore _highScores;
    private readonly GameEngine _engine;

    private Difficulty _selectedDifficulty = Difficulty.Normal;
    private bool _soundEnabled = true;

    public MenuController(Renderer renderer, HighScoreStore highScores, GameEngine engine)
    {
        _renderer = renderer;
        _highScores = highScores;
        _engine = engine;
    }

    public void RunMainLoop()
    {
        var selectedIndex = 0;

        while (true)
        {
            var action = ShowMainDirectory(ref selectedIndex);
            switch (action)
            {
                case MenuAction.StartGame:
                    RunGameSession();
                    break;

                case MenuAction.Difficulty:
                    ShowDifficultyMenu();
                    break;

                case MenuAction.ItemGuide:
                    ShowItemGuide();
                    break;

                case MenuAction.HighScores:
                    ShowHighScores();
                    break;

                case MenuAction.Exit:
                    ShowExitScreen();
                    return;
            }
        }
    }

    private MenuAction ShowMainDirectory(ref int selectedIndex)
    {
        const int itemCount = 5;

        while (true)
        {
            _renderer.Clear();
            var diffConfig = DifficultyConfig.Get(_selectedDifficulty);
            var soundIcon = _soundEnabled ? "🔊 开启" : "🔇 关闭";

            Console.WriteLine("╔════════════════════════════════════════════════╗");
            Console.WriteLine("║        ✨ 天降财宝 · SKY CATCHER ✨            ║");
            Console.WriteLine("║        经典电视街机风格终端接宝小游戏          ║");
            Console.WriteLine("╠════════════════════════════════════════════════╣");
            Console.WriteLine("║                  📂 游戏目录                   ║");
            Console.WriteLine("╠════════════════════════════════════════════════╣");

            var labels = new[]
            {
                "1. 🎮 开始游戏",
                $"2. ⚙️  难度选择（当前：{diffConfig.Emoji} {diffConfig.Name}）",
                "3. 📖 道具图鉴与操作说明",
                $"4. 🏆 历史排行榜（最高分：{_highScores.BestScore}）",
                "5. 🚪 退出游戏"
            };

            for (var i = 0; i < labels.Length; i++)
            {
                var isSelected = i == selectedIndex;
                var prefix = isSelected ? "  ▶ " : "    ";
                if (isSelected)
                {
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"{prefix}{labels[i]}");
                    Console.ResetColor();
                }
                else
                {
                    Console.WriteLine($"{prefix}{labels[i]}");
                }
            }

            Console.WriteLine("╠════════════════════════════════════════════════╣");
            Console.WriteLine($"║  音效: {soundIcon} (按 M 切换)                 ║");
            Console.WriteLine("║  💰 金币  💎 宝石  💊 药品  💣 炸弹  ❄️ 雪花   ║");
            Console.WriteLine("╚════════════════════════════════════════════════╝");
            Console.WriteLine("  使用 ↑/↓ 选择并按 Enter 确认，或直接按数字键 1-5");

            var key = Console.ReadKey(intercept: true).Key;
            switch (key)
            {
                case ConsoleKey.UpArrow or ConsoleKey.W:
                    selectedIndex = (selectedIndex - 1 + itemCount) % itemCount;
                    break;

                case ConsoleKey.DownArrow or ConsoleKey.S:
                    selectedIndex = (selectedIndex + 1) % itemCount;
                    break;

                case ConsoleKey.Enter or ConsoleKey.Spacebar:
                    return (MenuAction)selectedIndex;

                case ConsoleKey.D1 or ConsoleKey.NumPad1:
                    selectedIndex = 0;
                    return MenuAction.StartGame;

                case ConsoleKey.D2 or ConsoleKey.NumPad2:
                    selectedIndex = 1;
                    return MenuAction.Difficulty;

                case ConsoleKey.D3 or ConsoleKey.NumPad3:
                    selectedIndex = 2;
                    return MenuAction.ItemGuide;

                case ConsoleKey.D4 or ConsoleKey.NumPad4:
                    selectedIndex = 3;
                    return MenuAction.HighScores;

                case ConsoleKey.D5 or ConsoleKey.NumPad5 or ConsoleKey.Escape or ConsoleKey.Q:
                    selectedIndex = 4;
                    return MenuAction.Exit;

                case ConsoleKey.M:
                    _soundEnabled = !_soundEnabled;
                    break;
            }
        }
    }

    private void RunGameSession()
    {
        while (true)
        {
            var summary = _engine.Run(_selectedDifficulty, _soundEnabled);
            if (summary.ReturnedToMenu)
                return;

            var playAgain = ShowGameOverScreen(summary);
            if (!playAgain)
                return;
        }
    }

    private bool ShowGameOverScreen(GameSummary summary)
    {
        var diff = DifficultyConfig.Get(summary.Difficulty);

        _renderer.Clear();
        Console.WriteLine("╔════════════════════════════════════════════════╗");
        Console.WriteLine("║                 💀 游戏结束 💀                 ║");
        Console.WriteLine("╠════════════════════════════════════════════════╣");
        if (summary.IsNewRecord)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("║          🎉 恭喜！刷新最高分纪录！ 🎉          ║");
            Console.ResetColor();
            Console.WriteLine("╠════════════════════════════════════════════════╣");
        }

        Console.WriteLine($"  难度模式  ：{diff.Emoji} {diff.Name}");
        Console.WriteLine($"  最终积分  ：🏆 {summary.Score}");
        Console.WriteLine($"  存活时间  ：⏱  {Renderer.FormatTime(summary.SurvivedSeconds)}");
        Console.WriteLine($"  收集金币  ：💰 {summary.CoinsCollected} 个");
        Console.WriteLine($"  收集宝石  ：💎 {summary.GemsCollected} 个");
        Console.WriteLine($"  拾取药品  ：💊 {summary.PotionsCollected} 个");
        Console.WriteLine($"  撞击炸弹  ：💣 {summary.BombsHit} 次");
        Console.WriteLine($"  雪花冻结  ：❄️  {summary.SnowflakesHit} 次");
        Console.WriteLine("╚════════════════════════════════════════════════╝");
        Console.WriteLine("  按 [Enter / R] 再来一局   |   按 [Esc / Q] 返回目录");

        while (true)
        {
            var key = Console.ReadKey(intercept: true).Key;
            if (key is ConsoleKey.Enter or ConsoleKey.R or ConsoleKey.Spacebar)
                return true;
            if (key is ConsoleKey.Escape or ConsoleKey.Q or ConsoleKey.M)
                return false;
        }
    }

    private void ShowDifficultyMenu()
    {
        var presets = DifficultyConfig.Presets;
        var index = Array.FindIndex(presets, p => p.Level == _selectedDifficulty);
        if (index < 0) index = 1;

        while (true)
        {
            _renderer.Clear();
            Console.WriteLine("╔════════════════════════════════════════════════╗");
            Console.WriteLine("║                  ⚙️  难度选择                  ║");
            Console.WriteLine("╠════════════════════════════════════════════════╣");

            for (var i = 0; i < presets.Length; i++)
            {
                var p = presets[i];
                var isSelected = i == index;
                var prefix = isSelected ? "  ▶ " : "    ";
                var currentTag = p.Level == _selectedDifficulty ? " [当前]" : "";

                if (isSelected)
                    Console.ForegroundColor = ConsoleColor.Yellow;

                Console.WriteLine($"{prefix}{i + 1}. {p.Emoji} {p.Name}{currentTag}");
                Console.WriteLine($"       初始生命 {p.StartingLives} (上限 {p.MaxLives}) | 积分倍率 x{p.ScoreMultiplier:0.##} | 冻结 {p.FreezeDuration:0.#}s");

                if (isSelected)
                    Console.ResetColor();
            }

            Console.WriteLine("╚════════════════════════════════════════════════╝");
            Console.WriteLine("  ↑/↓ 选择，Enter 确认，Esc/Q 返回游戏目录");

            var key = Console.ReadKey(intercept: true).Key;
            switch (key)
            {
                case ConsoleKey.UpArrow or ConsoleKey.W:
                    index = (index - 1 + presets.Length) % presets.Length;
                    break;

                case ConsoleKey.DownArrow or ConsoleKey.S:
                    index = (index + 1) % presets.Length;
                    break;

                case ConsoleKey.Enter or ConsoleKey.Spacebar:
                    _selectedDifficulty = presets[index].Level;
                    return;

                case ConsoleKey.D1 or ConsoleKey.NumPad1:
                    _selectedDifficulty = presets[0].Level;
                    return;

                case ConsoleKey.D2 or ConsoleKey.NumPad2:
                    _selectedDifficulty = presets[1].Level;
                    return;

                case ConsoleKey.D3 or ConsoleKey.NumPad3:
                    _selectedDifficulty = presets[2].Level;
                    return;

                case ConsoleKey.Escape or ConsoleKey.Q:
                    return;
            }
        }
    }

    private void ShowItemGuide()
    {
        _renderer.Clear();
        Console.WriteLine("╔════════════════════════════════════════════════╗");
        Console.WriteLine("║               📖 道具图鉴与说明                ║");
        Console.WriteLine("╠════════════════════════════════════════════════╣");

        foreach (var type in Enum.GetValues<ItemType>())
        {
            Console.WriteLine($"  {ItemCatalog.GetEmoji(type)}  {ItemCatalog.GetName(type)}  —  {ItemCatalog.GetEffect(type)}");
        }

        Console.WriteLine("╠════════════════════════════════════════════════╣");
        Console.WriteLine("  角色状态：");
        Console.WriteLine("  🤠  正常状态（可左右移动接取物品）");
        Console.WriteLine("  🥶  冻结状态（被雪花击中，暂时无法移动）");
        Console.WriteLine("  😵  受伤状态（被炸弹击中时的短暂硬直提示）");
        Console.WriteLine("╠════════════════════════════════════════════════╣");
        Console.WriteLine("  键位操作：");
        Console.WriteLine("  ← / A      向左移动");
        Console.WriteLine("  → / D      向右移动");
        Console.WriteLine("  P / Space  暂停 / 继续游戏");
        Console.WriteLine("  Q / Esc    游戏中返回游戏目录");
        Console.WriteLine("  M          主目录中开关音效");
        Console.WriteLine("╠════════════════════════════════════════════════╣");
        Console.WriteLine("  规则提示：物体落入地面后自动消失，生命值归 0");
        Console.WriteLine("  时游戏结束。随时间推移掉落速度会越来越快！");
        Console.WriteLine("╚════════════════════════════════════════════════╝");
        Console.WriteLine("  按任意键返回游戏目录...");
        Console.ReadKey(intercept: true);
    }

    private void ShowHighScores()
    {
        while (true)
        {
            _renderer.Clear();
            Console.WriteLine("╔════════════════════════════════════════════════╗");
            Console.WriteLine("║                 🏆 历史排行榜                  ║");
            Console.WriteLine("╠════════════════════════════════════════════════╣");

            if (_highScores.Entries.Count == 0)
            {
                Console.WriteLine("  暂无记录，快去挑战第一局吧！");
            }
            else
            {
                Console.WriteLine("  名次   分数   难度   💰   💎   时长   时间");
                Console.WriteLine("  ──────────────────────────────────────────────");
                for (var i = 0; i < _highScores.Entries.Count; i++)
                {
                    var e = _highScores.Entries[i];
                    var medal = i switch
                    {
                        0 => "🥇",
                        1 => "🥈",
                        2 => "🥉",
                        _ => $" {i + 1}"
                    };
                    var diffEmoji = DifficultyConfig.Get(e.Difficulty).Emoji;
                    Console.WriteLine($"   {medal}   {e.Score,5}    {diffEmoji}    {e.Coins,2}   {e.Gems,2}   {Renderer.FormatTime(e.SurvivedSeconds)}  {e.PlayedAt}");
                }
            }

            Console.WriteLine("╚════════════════════════════════════════════════╝");
            Console.WriteLine("  按 [C] 清空排行榜   |   按任意其他键返回目录");

            var key = Console.ReadKey(intercept: true).Key;
            if (key == ConsoleKey.C)
            {
                _highScores.Clear();
                continue;
            }
            return;
        }
    }

    private void ShowExitScreen()
    {
        _renderer.Clear();
        Console.WriteLine("👋 感谢游玩《天降财宝 · Sky Catcher》！下次再见！");
    }
}
