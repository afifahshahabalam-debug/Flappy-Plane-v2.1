using FlappyPlane.Models;

namespace FlappyPlane.Data;

// WHAT IT DOES: Keeps every finished two-player match in memory and in matches.json.
// WHERE IT IS USED: MatchService (saves results) and HistoryService (Batch 2).
public class MatchRepository
{
    private readonly JsonFileStore<MatchRecord> _store;
    private readonly List<MatchRecord> _items;
    private readonly object _lock = new();

    public MatchRepository(string dataFolder)
    {
        _store = new JsonFileStore<MatchRecord>(dataFolder, "matches.json");
        _items = _store.ReadAll();
    }

    public MatchRecord Add(MatchRecord record)
    {
        lock (_lock)
        {
            if (string.IsNullOrEmpty(record.MatchId))
            {
                record.MatchId = Guid.NewGuid().ToString("N");
            }
            _items.Add(record);
            _store.WriteAll(_items);
            return record;
        }
    }

    // A copy of all matches (oldest first).
    public List<MatchRecord> GetAll()
    {
        lock (_lock)
        {
            return new List<MatchRecord>(_items);
        }
    }

    // All matches this player took part in (oldest first).
    public List<MatchRecord> GetForPlayer(string username)
    {
        lock (_lock)
        {
            return _items
                .Where(m => string.Equals(m.Player1, username, StringComparison.OrdinalIgnoreCase)
                         || string.Equals(m.Player2, username, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }
}
