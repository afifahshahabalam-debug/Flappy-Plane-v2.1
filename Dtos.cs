using FlappyPlane.DSA;
using FlappyPlane.Models;

namespace FlappyPlane.Backend;

// Small "shape" classes (records) for what the REST API receives and returns.
// Property names become camelCase in JSON (Username -> "username").

// ---- requests ----
public record RegisterRequest(string? Username);
public record ScoreRequest(string? Username, int Score, int SurvivalMs);

// ---- leaderboard ----
public record LeaderboardRow(int Rank, string Username, int Score);
public record RankResult(string Username, string Board, int? Rank, int Score, int TotalPlayers);
public record SubmitScoreResult(string Username, int Score, int BestScore, bool IsNewBest, int? Rank);
public record DistributionResult(int BucketSize, int TotalGames, int Min, int Max, int Median, List<ScoreBucket> Buckets);
public record PriorityQueueView(string Display, List<LeaderboardEntry> Items);

// ---- match history (one match at a time, for Previous / Next) ----
public record HistoryMatchView(
    string MatchId,
    string Opponent,
    int YourScore,
    int OpponentScore,
    int YourSurvivalMs,
    int OpponentSurvivalMs,
    string Result,       // "win", "loss" or "draw"
    string EndReason,    // "normal" or "forfeit"
    DateTime PlayedAt);

public record HistoryResult(int Position, int Total, bool HasPrevious, bool HasNext, HistoryMatchView? Match);
