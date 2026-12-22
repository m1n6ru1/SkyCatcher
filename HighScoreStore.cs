using System.Text.Json;

namespace SkyCatcher;

/// <summary>
/// 排行榜本地持久化存储（JSON）
/// </summary>
public sealed class HighScoreStore
{
    private const int MaxEntries = 10;
    private readonly string _filePath;
    private readonly List<HighScoreEntry> _entries = [];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public HighScoreStore()
    {
        var baseDir = AppContext.BaseDirectory;
        _filePath = Path.Combine(baseDir, "highscores.json");
        Load();
    }

    public IReadOnlyList<HighScoreEntry> Entries => _entries;

    public int BestScore => _entries.Count > 0 ? _entries[0].Score : 0;

    public bool Record(GameSummary summary)
    {
        if (summary.Score <= 0)
            return false;

        var previousBest = BestScore;

        _entries.Add(new HighScoreEntry
        {
            Score = summary.Score,
            Difficulty = summary.Difficulty,
            Coins = summary.CoinsCollected,
            Gems = summary.GemsCollected,
            SurvivedSeconds = (int)Math.Round(summary.SurvivedSeconds),
            PlayedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
        });

        _entries.Sort((a, b) =>
        {
            var cmp = b.Score.CompareTo(a.Score);
            return cmp != 0 ? cmp : b.SurvivedSeconds.CompareTo(a.SurvivedSeconds);
        });

        if (_entries.Count > MaxEntries)
            _entries.RemoveRange(MaxEntries, _entries.Count - MaxEntries);

        Save();
        return summary.Score > previousBest;
    }

    public void Clear()
    {
        _entries.Clear();
        Save();
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return;

            var json = File.ReadAllText(_filePath);
            var loaded = JsonSerializer.Deserialize<List<HighScoreEntry>>(json, JsonOptions);
            if (loaded is not null)
            {
                _entries.Clear();
                _entries.AddRange(loaded.OrderByDescending(e => e.Score).Take(MaxEntries));
            }
        }
        catch
        {
            // 忽略损坏的历史存档，保持游戏可正常运行
        }
    }

    private void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(_entries, JsonOptions);
            File.WriteAllText(_filePath, json);
        }
        catch
        {
            // 只读目录等场景下忽略保存失败
        }
    }
}
