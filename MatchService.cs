using FlappyPlane.Data;
using FlappyPlane.DSA;
using FlappyPlane.Models;

namespace FlappyPlane.Backend.Services;

// What happened when a client reported "game over".
public record ReportOutcome(ActiveMatch? Match, bool Accepted, bool BothFinished, int FinalScore);

// Owns every running match: creates it, tracks scores, decides the winner,
// saves the result and updates the players' statistics.
// It knows nothing about SignalR - GameNotifier and GameHub do the sending.
// DSA used: RecentEventsStack (the "recent matches" panel) and Dictionary (find a player's match).
public class MatchService
{
    private const int RecentCapacity = 10;

    private readonly PlayerRepository _players;
    private readonly MatchRepository _matchRepo;

    // username -> the match that player is in (two entries per match).
    private readonly Dictionary<string, ActiveMatch> _matchByUser = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _activeIds = new();

    // Last finished matches, newest on top of the stack.
    private readonly RecentEventsStack<MatchRecord> _recent = new(RecentCapacity);

    private readonly object _lock = new();

    public MatchService(PlayerRepository players, MatchRepository matchRepo)
    {
        _players = players;
        _matchRepo = matchRepo;

        // After a restart, refill the stack from the saved file (oldest first, so the newest ends on top).
        List<MatchRecord> all = _matchRepo.GetAll();
        int start = Math.Max(0, all.Count - RecentCapacity);
        for (int i = start; i < all.Count; i++)
        {
            _recent.Push(all[i]);
        }
    }

    public int ActiveCount
    {
        get { lock (_lock) { return _activeIds.Count; } }
    }

    public ActiveMatch CreateMatch(string player1, string player2)
    {
        var match = new ActiveMatch(
            Guid.NewGuid().ToString("N"),
            player1,
            player2,
            Random.Shared.Next(1, int.MaxValue));

        lock (_lock)
        {
            _activeIds.Add(match.MatchId);
            _matchByUser[player1] = match;
            _matchByUser[player2] = match;
        }
        return match;
    }

    public bool IsInMatch(string username)
    {
        lock (_lock)
        {
            return _matchByUser.ContainsKey(username);
        }
    }

    public ActiveMatch? GetMatchOf(string username)
    {
        lock (_lock)
        {
            return _matchByUser.TryGetValue(username, out ActiveMatch? match) ? match : null;
        }
    }

    // Called when the countdown is over and both planes start flying.
    public void MarkPlaying(ActiveMatch match)
    {
        lock (_lock)
        {
            if (match.IsFinished) return;
            match.IsPlaying = true;
            match.StartedAtUtc = DateTime.UtcNow;
        }
    }

    // Live score update. Returns the match, or null if the update should be ignored.
    public ActiveMatch? UpdateScore(string username, int score)
    {
        lock (_lock)
        {
            if (!_matchByUser.TryGetValue(username, out ActiveMatch? match)) return null;
            if (!match.IsPlaying || match.IsFinished) return null;

            match.SetScore(username, score);
            return match;
        }
    }

    // A player crashed. Stores the final score and survival time.
    public ReportOutcome ReportGameOver(string username, int score, int survivalMs)
    {
        lock (_lock)
        {
            if (!_matchByUser.TryGetValue(username, out ActiveMatch? match))
                return new ReportOutcome(null, false, false, 0);
            if (!match.IsPlaying || match.IsFinished)
                return new ReportOutcome(null, false, false, 0);

            bool isPlayer1 = match.IsPlayer1(username);
            bool alreadyReported = isPlayer1 ? match.Done1 : match.Done2;
            if (alreadyReported)
                return new ReportOutcome(match, false, false, 0);

            match.SetScore(username, score);
            if (isPlayer1)
            {
                match.Done1 = true;
                match.Survival1 = survivalMs;
            }
            else
            {
                match.Done2 = true;
                match.Survival2 = survivalMs;
            }

            int finalScore = isPlayer1 ? match.Score1 : match.Score2;
            return new ReportOutcome(match, true, match.BothDone, finalScore);
        }
    }

    // Ends the match, saves it and updates statistics.
    // forfeitedUser = the player who disconnected (null for a normal finish).
    // Returns null if the match was already finished (so it can never be saved twice).
    public MatchRecord? Finish(ActiveMatch match, string endReason, string? forfeitedUser)
    {
        lock (_lock)
        {
            if (match.IsFinished) return null;
            match.IsFinished = true;

            // A player who never reported gets "time since the start" as survival time.
            int elapsed = 0;
            if (match.StartedAtUtc != null)
            {
                double ms = (DateTime.UtcNow - match.StartedAtUtc.Value).TotalMilliseconds;
                elapsed = (int)Math.Min(ms, GameRules.MaxSurvivalMs);
            }
            if (!match.Done1) match.Survival1 = elapsed;
            if (!match.Done2) match.Survival2 = elapsed;

            string? winner = forfeitedUser != null
                ? match.OpponentOf(forfeitedUser)
                : DecideWinner(match);

            var record = new MatchRecord
            {
                MatchId = match.MatchId,
                Player1 = match.Player1,
                Player2 = match.Player2,
                Score1 = match.Score1,
                Score2 = match.Score2,
                SurvivalMs1 = match.Survival1,
                SurvivalMs2 = match.Survival2,
                Winner = winner,
                EndReason = endReason,
                PlayedAt = DateTime.UtcNow
            };
            _matchRepo.Add(record);

            UpdateStats(match.Player1, winner);
            UpdateStats(match.Player2, winner);

            _recent.Push(record);

            // Free both players so they can search for a new match.
            _matchByUser.Remove(match.Player1);
            _matchByUser.Remove(match.Player2);
            _activeIds.Remove(match.MatchId);

            return record;
        }
    }

    // Higher score wins. Equal score: the longer survival wins. Still equal: draw (null).
    private static string? DecideWinner(ActiveMatch m)
    {
        if (m.Score1 != m.Score2)
            return m.Score1 > m.Score2 ? m.Player1 : m.Player2;

        if (m.Survival1 != m.Survival2)
            return m.Survival1 > m.Survival2 ? m.Player1 : m.Player2;

        return null;
    }

    private void UpdateStats(string username, string? winner)
    {
        _players.Update(username, p =>
        {
            p.GamesPlayed++;
            if (winner == null) return;   // a draw is neither a win nor a loss

            if (string.Equals(p.Username, winner, StringComparison.OrdinalIgnoreCase)) p.Wins++;
            else p.Losses++;
        });
    }

    // ---------- recent matches (stack) ----------

    public List<MatchRecord> GetRecent(int n)
    {
        lock (_lock)
        {
            return _recent.ToList().Take(Math.Clamp(n, 1, RecentCapacity)).ToList();
        }
    }

    public string GetRecentDisplay()
    {
        lock (_lock)
        {
            return _recent.Display();
        }
    }
}
