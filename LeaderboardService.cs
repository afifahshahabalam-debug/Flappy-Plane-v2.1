using FlappyPlane.Data;
using FlappyPlane.DSA;
using FlappyPlane.Models;

namespace FlappyPlane.Backend.Services;

// Everything about scores and leaderboards. This is where most /DSA classes are used:
//   MergeSort            -> global board sorted by score
//   BubbleSort           -> global board "sort by name"
//   QuickSort            -> multiplayer board sorted by wins
//   SelectionSort        -> multiplayer board "sort by name"
//   InsertionSort        -> a new best score is inserted into the sorted cache (_sortedGlobal)
//   LeaderboardPriorityQueue -> Top-N
//   BinarySearch         -> "My rank" (iterative for global, recursive for multiplayer)
//   LinearSearch         -> the name search box
//   CountingSort         -> score distribution chart
public class LeaderboardService
{
    private const int BucketSize = 5;

    private readonly PlayerRepository _players;
    private readonly ScoreRepository _scores;

    // A leaderboard that is ALWAYS kept sorted (best score first, one row per player).
    // Built once with merge sort when the server starts; after that each new best
    // score is placed with insertion sort. "My rank" then uses binary search on it.
    private readonly List<LeaderboardEntry> _sortedGlobal;
    private readonly object _lock = new();

    public LeaderboardService(PlayerRepository players, ScoreRepository scores)
    {
        _players = players;
        _scores = scores;
        _sortedGlobal = MergeSort.Sort(BuildGlobalEntries(), ByScoreDescending);
    }

    // ---------- comparers: "a negative number means a comes first" ----------

    private static int ByScoreDescending(LeaderboardEntry a, LeaderboardEntry b)
    {
        int byScore = b.Score.CompareTo(a.Score);
        if (byScore != 0) return byScore;
        return string.Compare(a.Username, b.Username, StringComparison.OrdinalIgnoreCase);
    }

    private static int ByName(LeaderboardEntry a, LeaderboardEntry b)
    {
        return string.Compare(a.Username, b.Username, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- building the raw (unsorted) rows ----------

    // Global board: every player who has a best score above 0.
    private List<LeaderboardEntry> BuildGlobalEntries()
    {
        return _players.GetAll()
            .Where(p => p.BestScore > 0)
            .Select(p => new LeaderboardEntry { Username = p.Username, Score = p.BestScore })
            .ToList();
    }

    // Multiplayer board: every player who has finished at least one win or loss. Score = wins.
    private List<LeaderboardEntry> BuildMultiplayerEntries()
    {
        return _players.GetAll()
            .Where(p => p.Wins + p.Losses > 0)
            .Select(p => new LeaderboardEntry { Username = p.Username, Score = p.Wins })
            .ToList();
    }

    // Adds the rank to each row. Binary search finds the first position of that score
    // in the list that is sorted by score, so players with equal scores share a rank.
    private static List<LeaderboardRow> ToRows(List<LeaderboardEntry> toShow, List<LeaderboardEntry> sortedByScore)
    {
        var rows = new List<LeaderboardRow>();
        foreach (LeaderboardEntry entry in toShow)
        {
            int rank = BinarySearch.GetRank(sortedByScore, entry.Score);
            rows.Add(new LeaderboardRow(rank, entry.Username, entry.Score));
        }
        return rows;
    }

    private static bool WantsNameSort(string? sort)
    {
        return string.Equals(sort, "name", StringComparison.OrdinalIgnoreCase);
    }

    // ---------- leaderboards ----------

    // sort = "score" (default, merge sort) or "name" (bubble sort). query = name search.
    public List<LeaderboardRow> GetGlobal(string? sort, string? query)
    {
        List<LeaderboardEntry> byScore = MergeSort.Sort(BuildGlobalEntries(), ByScoreDescending);

        var shown = new List<LeaderboardEntry>(byScore);
        if (WantsNameSort(sort))
        {
            BubbleSort.Sort(shown, ByName);
        }
        shown = LinearSearch.SearchByName(shown, e => e.Username, query ?? "");

        return ToRows(shown, byScore);
    }

    // sort = "wins" (default, quick sort) or "name" (selection sort). query = name search.
    public List<LeaderboardRow> GetMultiplayer(string? sort, string? query)
    {
        List<LeaderboardEntry> byWins = BuildMultiplayerEntries();
        QuickSort.Sort(byWins, ByScoreDescending);

        var shown = new List<LeaderboardEntry>(byWins);
        if (WantsNameSort(sort))
        {
            SelectionSort.Sort(shown, ByName);
        }
        shown = LinearSearch.SearchByName(shown, e => e.Username, query ?? "");

        return ToRows(shown, byWins);
    }

    // Top N of the global board using the priority queue.
    public List<LeaderboardRow> GetTop(int n)
    {
        n = Math.Clamp(n, 1, 50);

        // Players come in registration order (unsorted); the queue puts them in priority order.
        var queue = new LeaderboardPriorityQueue();
        foreach (LeaderboardEntry entry in BuildGlobalEntries())
        {
            queue.Enqueue(entry);
        }
        List<LeaderboardEntry> top = queue.GetTopN(n);

        lock (_lock)
        {
            return ToRows(top, _sortedGlobal);
        }
    }

    // "My rank". board = "global" (default) or "multiplayer". Returns null if no such player.
    public RankResult? GetRank(string username, string? board)
    {
        Player? player = _players.Get(username);
        if (player == null) return null;

        bool multiplayer = string.Equals(board, "multiplayer", StringComparison.OrdinalIgnoreCase);

        if (!multiplayer)
        {
            lock (_lock)
            {
                int total = _sortedGlobal.Count;
                if (player.BestScore <= 0)
                {
                    return new RankResult(player.Username, "global", null, 0, total);
                }
                int rank = BinarySearch.GetRank(_sortedGlobal, player.BestScore);   // iterative version
                return new RankResult(player.Username, "global", rank == -1 ? (int?)null : rank, player.BestScore, total);
            }
        }

        List<LeaderboardEntry> byWins = BuildMultiplayerEntries();
        QuickSort.Sort(byWins, ByScoreDescending);

        if (player.Wins + player.Losses == 0)
        {
            return new RankResult(player.Username, "multiplayer", null, 0, byWins.Count);
        }
        int winRank = BinarySearch.GetRank(byWins, player.Wins, useRecursive: true);   // recursive version
        return new RankResult(player.Username, "multiplayer", winRank == -1 ? (int?)null : winRank, player.Wins, byWins.Count);
    }

    // ---------- saving a single-player score ----------

    public bool TrySubmitScore(string? username, int score, int survivalMs,
                               out SubmitScoreResult? result, out string? error)
    {
        result = null;
        error = null;

        Player? player = _players.Get(username ?? "");
        if (player == null)
        {
            error = "Unknown player. Please register first.";
            return false;
        }
        if (score < 0 || score > GameRules.MaxScore)
        {
            error = $"Score must be between 0 and {GameRules.MaxScore}.";
            return false;
        }
        if (survivalMs < 0 || survivalMs > GameRules.MaxSurvivalMs)
        {
            error = "Survival time is not valid.";
            return false;
        }

        _scores.Add(new ScoreRecord
        {
            Username = player.Username,
            Score = score,
            SurvivalMs = survivalMs,
            PlayedAt = DateTime.UtcNow
        });

        bool isNewBest = false;
        Player? updated = _players.Update(player.Username, p =>
        {
            p.GamesPlayed++;
            if (score > p.BestScore)
            {
                p.BestScore = score;
                isNewBest = true;
            }
        });

        if (updated == null)
        {
            error = "Unknown player. Please register first.";
            return false;
        }

        if (isNewBest)
        {
            PlaceInSortedCache(updated.Username, updated.BestScore);
        }

        int? rank = null;
        if (updated.BestScore > 0)
        {
            lock (_lock)
            {
                int found = BinarySearch.GetRank(_sortedGlobal, updated.BestScore);
                rank = found == -1 ? (int?)null : found;
            }
        }

        result = new SubmitScoreResult(updated.Username, score, updated.BestScore, isNewBest, rank);
        return true;
    }

    // Removes the player's old row and inserts the new best score with INSERTION SORT.
    private void PlaceInSortedCache(string username, int bestScore)
    {
        lock (_lock)
        {
            int oldIndex = _sortedGlobal.FindIndex(e =>
                string.Equals(e.Username, username, StringComparison.OrdinalIgnoreCase));
            if (oldIndex >= 0)
            {
                _sortedGlobal.RemoveAt(oldIndex);
            }

            var entry = new LeaderboardEntry { Username = username, Score = bestScore };
            InsertionSort.InsertSorted(_sortedGlobal, entry, ByScoreDescending);
        }
    }

    // ---------- score distribution (counting sort / bucket sort) ----------

    public DistributionResult GetDistribution()
    {
        List<int> scores = _scores.GetAll().Select(s => s.Score).ToList();

        List<int> sorted = CountingSort.Sort(scores);   // ascending
        int min = sorted.Count == 0 ? 0 : sorted[0];
        int max = sorted.Count == 0 ? 0 : sorted[sorted.Count - 1];
        int median = sorted.Count == 0 ? 0 : sorted[sorted.Count / 2];

        List<ScoreBucket> buckets = CountingSort.BuildBuckets(scores, BucketSize);
        return new DistributionResult(BucketSize, scores.Count, min, max, median, buckets);
    }

    // ---------- views for the DSA Showcase page ----------

    public PriorityQueueView GetPriorityQueueView(int n)
    {
        var queue = new LeaderboardPriorityQueue();
        foreach (LeaderboardEntry entry in BuildGlobalEntries())
        {
            queue.Enqueue(entry);
        }
        return new PriorityQueueView(queue.Display(), queue.GetTopN(n));
    }

    public List<LeaderboardRow> GetSortedGlobalView()
    {
        lock (_lock)
        {
            return ToRows(_sortedGlobal, _sortedGlobal);
        }
    }
}
