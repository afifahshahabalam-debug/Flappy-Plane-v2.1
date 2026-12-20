using FlappyPlane.Models;

namespace FlappyPlane.Data;

// WHAT IT DOES: Keeps every finished single-player game in memory and in scores.json.
// WHERE IT IS USED: ScoreService / LeaderboardService (Batch 2).
public class ScoreRepository
{
    private readonly JsonFileStore<ScoreRecord> _store;
    private readonly List<ScoreRecord> _items;
    private readonly object _lock = new();

    public ScoreRepository(string dataFolder)
    {
        _store = new JsonFileStore<ScoreRecord>(dataFolder, "scores.json");
        _items = _store.ReadAll();
    }

    // Saves a new score and returns it (with its generated Id).
    public ScoreRecord Add(ScoreRecord record)
    {
        lock (_lock)
        {
            if (string.IsNullOrEmpty(record.Id))
            {
                record.Id = Guid.NewGuid().ToString("N");
            }
            _items.Add(record);
            _store.WriteAll(_items);
            return record;
        }
    }

    // A copy of all saved scores (oldest first).
    public List<ScoreRecord> GetAll()
    {
        lock (_lock)
        {
            return new List<ScoreRecord>(_items);
        }
    }
}
