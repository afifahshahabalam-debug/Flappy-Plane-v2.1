using FlappyPlane.DSA;

namespace FlappyPlane.Backend.Services;

public enum EnqueueStatus { Queued, Paired, AlreadyQueued, AlreadyInMatch }

public record EnqueueResult(EnqueueStatus Status, int QueueSize, ActiveMatch? Match);

// Two jobs:
//  1) Sessions: which SignalR connection belongs to which username.
//  2) The waiting room: a CircularQueue (our own DSA class). When two players are
//     waiting we dequeue both and ask MatchService to create their match.
public class MatchmakingService
{
    private readonly MatchService _matches;

    private readonly CircularQueue<string> _waitingRoom = new();
    private readonly Dictionary<string, string> _usernameByConnection = new();
    private readonly Dictionary<string, string> _connectionByUsername = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public MatchmakingService(MatchService matches)
    {
        _matches = matches;
    }

    // ---------- sessions ----------

    public void Attach(string connectionId, string username)
    {
        lock (_lock)
        {
            _usernameByConnection[connectionId] = username;
            _connectionByUsername[username] = connectionId;
        }
    }

    // Forgets a connection. Returns the username it belonged to (or null).
    public string? Detach(string connectionId)
    {
        lock (_lock)
        {
            if (!_usernameByConnection.Remove(connectionId, out string? username)) return null;

            // Only remove the reverse entry if it still points to THIS connection.
            if (_connectionByUsername.TryGetValue(username, out string? current) && current == connectionId)
            {
                _connectionByUsername.Remove(username);
            }
            return username;
        }
    }

    public string? GetUsername(string connectionId)
    {
        lock (_lock)
        {
            return _usernameByConnection.TryGetValue(connectionId, out string? name) ? name : null;
        }
    }

    public string? GetConnectionId(string username)
    {
        lock (_lock)
        {
            return _connectionByUsername.TryGetValue(username, out string? id) ? id : null;
        }
    }

    // ---------- waiting room ----------

    public EnqueueResult Enqueue(string username)
    {
        lock (_lock)
        {
            if (_matches.IsInMatch(username))
                return new EnqueueResult(EnqueueStatus.AlreadyInMatch, _waitingRoom.Count, null);

            if (_waitingRoom.Contains(username))
                return new EnqueueResult(EnqueueStatus.AlreadyQueued, _waitingRoom.Count, null);

            _waitingRoom.Enqueue(username);

            // Two players waiting? Take the two who have waited longest (FIFO) and pair them.
            if (_waitingRoom.Count >= 2)
            {
                string first = _waitingRoom.Dequeue();
                string second = _waitingRoom.Dequeue();
                ActiveMatch match = _matches.CreateMatch(first, second);
                return new EnqueueResult(EnqueueStatus.Paired, _waitingRoom.Count, match);
            }

            return new EnqueueResult(EnqueueStatus.Queued, _waitingRoom.Count, null);
        }
    }

    // Used by "Cancel" and by disconnects. Returns false if the player was not waiting.
    public bool RemoveFromQueue(string username)
    {
        lock (_lock)
        {
            return _waitingRoom.Remove(username);
        }
    }

    // ---------- views for the DSA Showcase page ----------

    public string GetQueueDisplay()
    {
        lock (_lock)
        {
            return _waitingRoom.Display();
        }
    }

    public List<string> GetQueueSnapshot()
    {
        lock (_lock)
        {
            return _waitingRoom.ToList();
        }
    }
}
