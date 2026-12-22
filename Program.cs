using System.Text;

namespace SkyCatcher;

internal static class Program
{
    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        var originalTitle = TryGetTitle();
        TrySetTitle("天降财宝 · Sky Catcher");
        TrySetCursorVisible(false);

        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = false;
            RestoreConsole(originalTitle);
        };

        try
        {
            var renderer = new Renderer();
            var highScores = new HighScoreStore();
            var engine = new GameEngine(renderer, highScores);
            var menu = new MenuController(renderer, highScores, engine);

            menu.RunMainLoop();
        }
        finally
        {
            RestoreConsole(originalTitle);
        }
    }

    private static void RestoreConsole(string? originalTitle)
    {
        try
        {
            Console.ResetColor();
            TrySetCursorVisible(true);
            if (!string.IsNullOrEmpty(originalTitle))
                TrySetTitle(originalTitle);
        }
        catch
        {
            // 忽略退出时的终端清理异常
        }
    }

    private static string? TryGetTitle()
    {
        try
        {
            return OperatingSystem.IsWindows() ? Console.Title : null;
        }
        catch
        {
            return null;
        }
    }

    private static void TrySetTitle(string title)
    {
        try
        {
            Console.Title = title;
        }
        catch
        {
            // 非交互式终端忽略
        }
    }

    private static void TrySetCursorVisible(bool visible)
    {
        try
        {
            Console.CursorVisible = visible;
        }
        catch
        {
            // 非交互式终端忽略
        }
    }
}
