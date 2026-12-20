using FlappyPlane.Models;
using Microsoft.AspNetCore.SignalR;

namespace FlappyPlane.Backend.Services;

// All "send a message to a browser" code lives here, so it can be used from
// the hub, from REST endpoints and from background tasks (the countdown).
// (A Hub object only lives for one call, so background work must use IHubContext.)
public class GameNotifier
{
    private readonly IHubContext<GameHub> _hub;
    private readonly MatchmakingService _matchmaking;
    private readonly MatchService _matches;
    private readonly ILogger<GameNotifier> _log;

    public GameNotifier(
        IHubContext<GameHub> hub,
        MatchmakingService matchmaking,
        MatchService matches,
        ILogger<GameNotifier> log)
    {
        _hub = hub;
        _matchmaking = matchmaking;
        _matches = matches;
        _log = log;
    }

    // ---------- basic sending ----------

    // Sends one event to one player (if that player is still connected).
    public async Task ToUserAsync(string username, string method, params object?[] args)
    {
        string? connectionId = _matchmaking.GetConnectionId(username);
        if (connectionId == null) return;

        try
        {
            await _hub.Clients.Client(connectionId).SendCoreAsync(method, args);
        }
        catch (Exception ex)
        {
            // A browser that just closed must never crash the server.
            _log.LogWarning(ex, "Could not send {Method} to {User}", method, username);
        }
    }

    public Task ToBothAsync(ActiveMatch match, string method, params object?[] args)
    {
        return Task.WhenAll(
            ToUserAsync(match.Player1, method, args),
            ToUserAsync(match.Player2, method, args));
    }

    public Task ToAllAsync(string method)
    {
        return _hub.Clients.All.SendAsync(method);
    }

    // ---------- the life of a match ----------

    // Runs in the background after two players were paired:
    // MatchFound -> 3,2,1 -> GameStart -> (safety timeout).
    public async Task RunMatchAsync(ActiveMatch match)
    {
        try
        {
            await ToUserAsync(match.Player1, "MatchFound", match.MatchId, match.Player2, match.Seed);
            await ToUserAsync(match.Player2, "MatchFound", match.MatchId, match.Player1, match.Seed);

            // Give both browsers a moment to switch to the game screen.
            await Task.Delay(800);

            for (int value = GameRules.CountdownSeconds; value >= 1; value--)
            {
                if (match.IsFinished) return;   // someone disconnected during the countdown
                await ToBothAsync(match, "Countdown", value);
                await Task.Delay(1000);
            }

            if (match.IsFinished) return;
            _matches.MarkPlaying(match);
            await ToBothAsync(match, "GameStart");

            // Safety net: if a browser freezes and never reports game over, end the match anyway.
            await Task.Delay(TimeSpan.FromMinutes(GameRules.MatchTimeoutMinutes));
            if (!match.IsFinished)
            {
                await CompleteMatchAsync(match, "normal", null);
            }
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Match {MatchId} failed", match.MatchId);
        }
    }

    // Finishes the match (once), saves it, tells both players and refreshes leaderboards.
    public async Task CompleteMatchAsync(ActiveMatch match, string endReason, string? forfeitedUser)
    {
        MatchRecord? record = _matches.Finish(match, endReason, forfeitedUser);
        if (record == null) return;   // already finished by someone else

        await SendResultAsync(record, record.Player1);
        await SendResultAsync(record, record.Player2);
        await ToAllAsync("LeaderboardChanged");
    }

    // The result is shown from each player's own point of view.
    private Task SendResultAsync(MatchRecord record, string username)
    {
        bool isPlayer1 = string.Equals(record.Player1, username, StringComparison.OrdinalIgnoreCase);

        var result = new
        {
            matchId = record.MatchId,
            winner = record.Winner,
            yourScore = isPlayer1 ? record.Score1 : record.Score2,
            opponentScore = isPlayer1 ? record.Score2 : record.Score1,
            yourSurvivalMs = isPlayer1 ? record.SurvivalMs1 : record.SurvivalMs2,
            opponentSurvivalMs = isPlayer1 ? record.SurvivalMs2 : record.SurvivalMs1,
            endReason = record.EndReason,
            youWon = string.Equals(record.Winner, username, StringComparison.OrdinalIgnoreCase)
        };

        return ToUserAsync(username, "MatchResult", result);
    }
}
