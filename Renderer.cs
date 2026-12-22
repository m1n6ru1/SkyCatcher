using System.Runtime.InteropServices;
using System.Text;

namespace SkyCatcher;

/// <summary>
/// 终端渲染器：基于双倍宽网格（每格 2 列）实现无闪烁 Emoji 游戏画面
/// </summary>
public sealed class Renderer
{
    public const int Columns = 20;
    public const int Rows = 16;

    // 边框内宽 = Columns * 2，总宽 = 边框内宽 + 2（左右各 1 字符竖线）
    private const int InnerWidth = Columns * 2;
    private const int RightBorderCol = InnerWidth + 2; // 1-based ANSI 列号

    private readonly bool _vtEnabled;

    public Renderer()
    {
        _vtEnabled = TryEnableVirtualTerminal();
    }

    public bool VirtualTerminalEnabled => _vtEnabled;

    public void Clear()
    {
        try
        {
            Console.Clear();
        }
        catch
        {
            // 非交互式 stdout 重定向时忽略
        }
    }

    public void RenderGameFrame(
        DifficultyConfig difficulty,
        int score,
        int bestScore,
        int lives,
        int maxLives,
        int coins,
        int gems,
        double elapsedSeconds,
        int playerColumn,
        double freezeRemaining,
        double hitFlashRemaining,
        bool isPaused,
        IReadOnlyList<FallingItem> items,
        FeedbackBanner? banner)
    {
        // 构建当前帧的网格内容（空位为两个空格）
        var grid = new string[Rows, Columns];
        for (var r = 0; r < Rows; r++)
        {
            for (var c = 0; c < Columns; c++)
                grid[r, c] = "  ";
        }

        // 填入掉落物（越靠近底部的物体优先覆盖）
        foreach (var item in items)
        {
            var r = item.GridRow;
            if (r >= 0 && r < Rows && item.Column >= 0 && item.Column < Columns)
            {
                grid[r, item.Column] = ItemCatalog.GetEmoji(item.Type);
            }
        }

        // 填入地面玩家角色
        var playerEmoji = freezeRemaining > 0
            ? "🥶"
            : hitFlashRemaining > 0
                ? "😵"
                : "🤠";

        grid[Rows - 1, Math.Clamp(playerColumn, 0, Columns - 1)] = playerEmoji;

        var sb = new StringBuilder(2048);

        if (_vtEnabled)
            sb.Append("\x1b[H");
        else
            SafeSetCursorTopLeft();

        // 顶部标题与状态栏
        AppendLine(sb, $"  ✨ 天降财宝 · Sky Catcher  [{difficulty.Emoji} {difficulty.Name}]");
        AppendLine(sb, $"  🏆 分数: {score,5}   🥇 最高: {Math.Max(score, bestScore),5}   ⏱ {FormatTime(elapsedSeconds)}");

        var hearts = BuildHeartsBar(lives, maxLives);
        AppendLine(sb, $"  生命: {hearts}  💰{coins}  💎{gems}");

        // 上边框
        AppendLine(sb, $"┌{new string('─', InnerWidth)}┐");

        // 游戏主区域（第 5 行起，1-based 行号为 5..5+Rows-1）
        const int firstGridAnsiRow = 5;
        for (var r = 0; r < Rows; r++)
        {
            var ansiRow = firstGridAnsiRow + r;
            sb.Append('│');
            for (var c = 0; c < Columns; c++)
            {
                sb.Append(grid[r, c]);
            }

            if (_vtEnabled)
            {
                // 使用绝对列号锁定右边框，防止某些终端字体下 ❄️ 宽度不一致导致边框抖动
                sb.Append($"\x1b[{ansiRow};{RightBorderCol}H│\x1b[K");
                sb.AppendLine();
            }
            else
            {
                sb.AppendLine("│");
            }
        }

        // 地面装饰与下边框
        AppendLine(sb, $"└{new string('═', InnerWidth)}┘");

        // 底部状态 / 冻结倒计时 / 提示消息
        if (isPaused)
        {
            AppendColoredLine(sb, "  ⏸  游戏已暂停  ——  按 P 或 Space 继续", ConsoleColor.Yellow);
        }
        else if (freezeRemaining > 0)
        {
            var barLen = (int)Math.Clamp(Math.Ceiling(freezeRemaining / difficulty.FreezeDuration * 10), 0, 10);
            var bar = new string('█', barLen) + new string('░', 10 - barLen);
            AppendColoredLine(sb, $"  🧊 冻结中! [{bar}] {freezeRemaining:F1}s 无法移动", ConsoleColor.Cyan);
        }
        else if (banner is not null && banner.RemainingSeconds > 0 && !string.IsNullOrEmpty(banner.Text))
        {
            AppendColoredLine(sb, $"  {banner.Text}", banner.Color);
        }
        else
        {
            AppendLine(sb, "  接住 💰/💎 得分，💊 回血，躲避 💣/❄️");
        }

        // 操作栏
        AppendLine(sb, "  操作: ←/→ 或 A/D 移动 | P/Space 暂停 | Q/Esc 返回目录");

        Console.Write(sb.ToString());
    }

    public static string BuildHeartsBar(int lives, int maxLives)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < maxLives; i++)
        {
            sb.Append(i < lives ? "❤️" : "🖤");
        }
        return sb.ToString();
    }

    public static string FormatTime(double seconds)
    {
        var ts = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return $"{(int)ts.TotalMinutes:D2}:{ts.Seconds:D2}";
    }

    private void AppendLine(StringBuilder sb, string text)
    {
        sb.Append(text);
        if (_vtEnabled)
            sb.Append("\x1b[K");
        sb.AppendLine();
    }

    private void AppendColoredLine(StringBuilder sb, string text, ConsoleColor color)
    {
        if (_vtEnabled)
        {
            sb.Append(GetAnsiColor(color));
            sb.Append(text);
            sb.Append("\x1b[0m\x1b[K");
            sb.AppendLine();
        }
        else
        {
            AppendLine(sb, text);
        }
    }

    private static string GetAnsiColor(ConsoleColor color) => color switch
    {
        ConsoleColor.Red     => "\x1b[91m",
        ConsoleColor.Green   => "\x1b[92m",
        ConsoleColor.Yellow  => "\x1b[93m",
        ConsoleColor.Blue    => "\x1b[94m",
        ConsoleColor.Magenta => "\x1b[95m",
        ConsoleColor.Cyan    => "\x1b[96m",
        ConsoleColor.Gray    => "\x1b[37m",
        _ => "\x1b[97m"
    };

    private static void SafeSetCursorTopLeft()
    {
        try
        {
            Console.SetCursorPosition(0, 0);
        }
        catch
        {
            // 忽略非交互式终端异常
        }
    }

    private static bool TryEnableVirtualTerminal()
    {
        if (Console.IsOutputRedirected)
            return false;

        if (!OperatingSystem.IsWindows())
            return true;

        try
        {
            const int stdOutputHandle = -11;
            const uint enableVirtualTerminalProcessing = 0x0004;

            var handle = GetStdHandle(stdOutputHandle);
            if (handle == IntPtr.Zero || handle == new IntPtr(-1))
                return false;

            if (!GetConsoleMode(handle, out var mode))
                return false;

            return SetConsoleMode(handle, mode | enableVirtualTerminalProcessing);
        }
        catch
        {
            return false;
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);
}
