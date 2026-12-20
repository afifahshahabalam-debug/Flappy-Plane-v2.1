using FlappyPlane.Backend.Services;
using FlappyPlane.Data;
using FlappyPlane.Models;
using Microsoft.AspNetCore.SignalR;

namespace FlappyPlane.Backend;

// The SignalR hub (URL: /gamehub). Browsers call the public methods below.
// The hub stays thin: the real work is done by MatchmakingService, MatchService and GameNotifier.
//
//   Client -> server: Identify, FindMatch, CancelMatch, SendScore, SendPosition, ReportGameOver
//   Server -> client: Identified, MatchSearching, MatchCancelled, MatchFound, Countdown, GameStart,
//                     OpponentScore, OpponentPosition, OpponentFinished, MatchResult,
//                     LeaderboardChanged, ErrorMessage
public class GameHub : Hub
{
    private readonly PlayerRepository _players;
    private readonly MatchmakingService _matchmaking;
    private readonly MatchService _matches;
    private readonly GameNotifier _notifier;

    public GameHub(
        PlayerRepository players,
        MatchmakingService matchmaking,
        MatchService matches,
        GameNotifier notifier)
    {
        _players = players;
        _matchmaking = matchmaking;
        _matches = matches;
        _notifier = notifier;
    }

    // ---------- client -> server ----------

    // First call after connecting: tells the server which registered player this browser is.
    public async Task Identify(string username)
    {
        Player? player = _players.Get(username ?? "");
        if (player == null)
        {
            await SendError("Unknown player. Please register first.");
            return;
        }
        string name = player.Username;   // the spelling saved at registration

        // Same browser switched to another player: the old player leaves.
        string? previousName = _matchmaking.GetUsername(Context.ConnectionId);
        if (previousName != null && !string.Equals(previousName, name, StringComparison.OrdinalIgnoreCase))
        {
            _matchmaking.Detach(Context.ConnectionId);
            await PlayerLeftAsync(previousName);
        }

        // The same player opened a second tab: the newest tab wins, the old one is dropped.
        string? otherConnection = _matchmaking.GetConnectionId(name);
        if (otherConnection != null && otherConnection != Context.ConnectionId)
        {
            _matchmaking.Detach(otherConnection);
            await PlayerLeftAsync(name);
        }

        _matchmaking.Attach(Context.ConnectionId, name);
        await Clients.Caller.SendAsync("Identified", name);
    }

    public async Task FindMatch()
    {
        string? user = _matchmaking.GetUsername(Context.ConnectionId);
        if (user == null)
        {
            await SendError("Please identify yourself first.");
            return;
        }

        EnqueueResult result = _matchmaking.Enqueue(user);
        switch (result.Status)
        {
            case EnqueueStatus.AlreadyInMatch:
                await SendError("You are already in a match.");
                break;

            case EnqueueStatus.AlreadyQueued:
                await SendError("You are already searching for a match.");
                break;

            case EnqueueStatus.Queued:
                await Clients.Caller.SendAsync("MatchSearching", result.QueueSize);
                break;

            case EnqueueStatus.Paired:
                // Not awaited on purpose: the countdown runs in the background.
                _ = _notifier.RunMatchAsync(result.Match!);
                break;
        }
    }

    public async Task CancelMatch()
    {
        string? user = _matchmaking.GetUsername(Context.ConnectionId);
        if (user == null) return;

        if (_matchmaking.RemoveFromQueue(user))
        {
            await Clients.Caller.SendAsync("MatchCancelled");
        }
        else if (_matches.IsInMatch(user))
        {
            await SendError("The match has already been found. You cannot cancel it now.");
        }
        else
        {
            await Clients.Caller.SendAsync("MatchCancelled");
        }
    }

    // Live score while playing -> forwarded to the opponent.
    public async Task SendScore(int score)
    {
        string? user = _matchmaking.GetUsername(Context.ConnectionId);
        if (user == null) return;
        if (score < 0 || score > GameRules.MaxScore) return;

        ActiveMatch? match = _matches.UpdateScore(user, score);
        if (match == null) return;

        await _notifier.ToUserAsync(match.OpponentOf(user), "OpponentScore", score);
    }

    // Plane height, sent about 10 times a second -> drawn as a ghost plane on the opponent's screen.
    public async Task SendPosition(double y)
    {
        string? user = _matchmaking.GetUsername(Context.ConnectionId);
        if (user == null) return;
        if (double.IsNaN(y) || double.IsInfinity(y)) return;

        ActiveMatch? match = _matches.GetMatchOf(user);
        if (match == null || !match.IsPlaying) return;

        await _notifier.ToUserAsync(match.OpponentOf(user), "OpponentPosition", y);
    }

    // The player crashed. When both players have crashed, the match is finished.
    public async Task ReportGameOver(int score, int survivalMs)
    {
        string? user = _matchmaking.GetUsername(Context.ConnectionId);
        if (user == null) return;

        score = Math.Clamp(score, 0, GameRules.MaxScore);
        survivalMs = Math.Clamp(survivalMs, 0, GameRules.MaxSurvivalMs);

        ReportOutcome outcome = _matches.ReportGameOver(user, score, survivalMs);
        if (!outcome.Accepted || outcome.Match == null) return;

        await _notifier.ToUserAsync(outcome.Match.OpponentOf(user), "OpponentFinished", outcome.FinalScore);

        if (outcome.BothFinished)
        {
            await _notifier.CompleteMatchAsync(outcome.Match, "normal", null);
        }
    }

    // ---------- disconnects ----------

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        string? user = _matchmaking.Detach(Context.ConnectionId);
        if (user != null)
        {
            await PlayerLeftAsync(user);
        }
        await base.OnDisconnectedAsync(exception);
    }

    // ---------- helpers ----------

    // A player is gone: remove them from the waiting room, and if they were in a match
    // the other player wins by forfeit.
    private async Task PlayerLeftAsync(string username)
    {
        _matchmaking.RemoveFromQueue(username);

        ActiveMatch? match = _matches.GetMatchOf(username);
        if (match != null)
        {
            await _notifier.CompleteMatchAsync(match, "forfeit", username);
        }
    }

    private Task SendError(string message)
    {
        return Clients.Caller.SendAsync("ErrorMessage", message);
    }
}
