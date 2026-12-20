using System.Text.RegularExpressions;
using FlappyPlane.Models;

namespace FlappyPlane.Data;

// WHAT IT DOES: Keeps all players in memory and saves them to players.json.
//   - _list  (List<Player>)            -> keeps the players in registration order
//   - _byName (Dictionary<string,Player>) -> finds a player by username in O(1),
//                                            ignoring upper/lower case
//   Every change is written to the file straight away ("write-through"),
//   so the data survives a server restart.
// WHERE IT IS USED: Endpoints (register/profile), ScoreService, MatchService, GameHub.
public class PlayerRepository
{
    // 3 to 16 characters: letters, digits and underscore only.
    private static readonly Regex UsernamePattern = new("^[A-Za-z0-9_]{3,16}$");

    private readonly JsonFileStore<Player> _store;
    private readonly List<Player> _list = new();
    private readonly Dictionary<string, Player> _byName = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public PlayerRepository(string dataFolder)
    {
        _store = new JsonFileStore<Player>(dataFolder, "players.json");

        foreach (Player player in _store.ReadAll())
        {
            _list.Add(player);
            _byName[player.Username] = player;
        }
    }

    // Tries to create a new player. On failure it returns false and explains why in "error".
    public bool TryRegister(string? username, out Player? player, out string? error)
    {
        player = null;
        error = null;

        string name = (username ?? "").Trim();

        if (name.Length == 0)
        {
            error = "Username cannot be empty.";
            return false;
        }
        if (!UsernamePattern.IsMatch(name))
        {
            error = "Username must be 3-16 characters: letters, digits or underscore.";
            return false;
        }

        lock (_lock)
        {
            if (_byName.ContainsKey(name))
            {
                error = "That username is already taken.";
                return false;
            }

            var created = new Player { Username = name, CreatedAt = DateTime.UtcNow };
            _list.Add(created);
            _byName[name] = created;
            Save();

            player = created.Clone();
            return true;
        }
    }

    public bool Exists(string username)
    {
        lock (_lock)
        {
            return _byName.ContainsKey(username ?? "");
        }
    }

    // Returns a COPY of the player, or null if there is no such username.
    public Player? Get(string username)
    {
        lock (_lock)
        {
            return _byName.TryGetValue(username ?? "", out Player? found) ? found.Clone() : null;
        }
    }

    // Returns copies of all players, in registration order.
    public List<Player> GetAll()
    {
        lock (_lock)
        {
            return _list.Select(p => p.Clone()).ToList();
        }
    }

    // Changes a player safely (under the lock), saves, and returns the updated copy.
    // Example: Update("ali", p => p.Wins++);
    public Player? Update(string username, Action<Player> change)
    {
        lock (_lock)
        {
            if (!_byName.TryGetValue(username ?? "", out Player? found)) return null;

            change(found);
            Save();
            return found.Clone();
        }
    }

    // Must be called while holding _lock.
    private void Save()
    {
        _store.WriteAll(_list);
    }
}
