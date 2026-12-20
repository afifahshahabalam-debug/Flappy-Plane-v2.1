using FlappyPlane.Backend.Services;
using FlappyPlane.Data;
using FlappyPlane.DSA;
using FlappyPlane.Models;

namespace FlappyPlane.Backend;

// All REST endpoints (URLs starting with /api). Each one is a small lambda:
// read the request, call a service, return JSON.
public static class Endpoints
{
    public static void MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder api = app.MapGroup("/api");

        // ---------- players ----------

        api.MapPost("/players/register", (RegisterRequest request, PlayerRepository players) =>
        {
            string name = (request.Username ?? "").Trim();
            if (players.Exists(name))
            {
                return Results.Conflict(new { error = "That username is already taken." });
            }
            if (!players.TryRegister(name, out Player? player, out string? error))
            {
                return Results.BadRequest(new { error });
            }
            return Results.Ok(player);
        });

        // Must come with the other "/players/..." routes; "search" is a fixed word so it wins over {username}.
        api.MapGet("/players/search", (string? q, PlayerRepository players) =>
        {
            List<Player> matches = LinearSearch.SearchByName(players.GetAll(), p => p.Username, q ?? "");
            return Results.Ok(matches);
        });

        api.MapGet("/players/{username}", (string username, PlayerRepository players) =>
        {
            Player? player = players.Get(username);
            if (player == null) return Results.NotFound(new { error = "Player not found." });
            return Results.Ok(player);
        });

        // ---------- single-player scores ----------

        api.MapPost("/scores", async (ScoreRequest request, LeaderboardService leaderboard, GameNotifier notifier) =>
        {
            if (!leaderboard.TrySubmitScore(request.Username, request.Score, request.SurvivalMs,
                                            out SubmitScoreResult? result, out string? error))
            {
                return Results.BadRequest(new { error });
            }

            // Tell every open browser to refresh its leaderboard.
            await notifier.ToAllAsync("LeaderboardChanged");
            return Results.Ok(result);
        });

        // ---------- leaderboards ----------

        api.MapGet("/leaderboard/global", (string? sort, string? q, LeaderboardService leaderboard) =>
            Results.Ok(leaderboard.GetGlobal(sort, q)));

        api.MapGet("/leaderboard/multiplayer", (string? sort, string? q, LeaderboardService leaderboard) =>
            Results.Ok(leaderboard.GetMultiplayer(sort, q)));

        api.MapGet("/leaderboard/top", (int? n, LeaderboardService leaderboard) =>
            Results.Ok(leaderboard.GetTop(n ?? 5)));

        api.MapGet("/leaderboard/rank/{username}", (string username, string? board, LeaderboardService leaderboard) =>
        {
            RankResult? rank = leaderboard.GetRank(username, board);
            if (rank == null) return Results.NotFound(new { error = "Player not found." });
            return Results.Ok(rank);
        });

        api.MapGet("/leaderboard/distribution", (LeaderboardService leaderboard) =>
            Results.Ok(leaderboard.GetDistribution()));

        // ---------- history and recent matches ----------

        // position 0 = newest match. Use hasPrevious / hasNext to enable the buttons.
        api.MapGet("/history/{username}", (string username, int? position, PlayerRepository players, HistoryService history) =>
        {
            Player? player = players.Get(username);
            if (player == null) return Results.NotFound(new { error = "Player not found." });
            return Results.Ok(history.GetHistory(player.Username, position ?? 0));
        });

        api.MapGet("/matches/recent", (int? n, MatchService matches) =>
            Results.Ok(matches.GetRecent(n ?? 5)));

        // ---------- DSA Showcase ----------

        api.MapGet("/dsa/state", (MatchmakingService matchmaking, MatchService matches, LeaderboardService leaderboard) =>
        {
            return Results.Ok(new
            {
                waitingRoom = new
                {
                    display = matchmaking.GetQueueDisplay(),
                    items = matchmaking.GetQueueSnapshot()
                },
                priorityQueue = leaderboard.GetPriorityQueueView(10),
                sortedLeaderboard = leaderboard.GetSortedGlobalView(),
                distribution = leaderboard.GetDistribution(),
                recentMatchesStack = new
                {
                    display = matches.GetRecentDisplay(),
                    items = matches.GetRecent(10)
                },
                activeMatches = matches.ActiveCount
            });
        });
    }
}
