namespace FlappyPlane.Backend.Services;

// The live state of ONE running two-player match (kept in memory only).
// When the match ends, MatchService turns it into a MatchRecord and saves it.
public class ActiveMatch
{
    private volatile bool _isFinished;

    public string MatchId { get; }
    public string Player1 { get; }
    public string Player2 { get; }
    public int Seed { get; }   // both players use this to generate identical obstacles

    public bool IsPlaying { get; set; }        // true after the 3-2-1 countdown
    public DateTime? StartedAtUtc { get; set; }

    public bool IsFinished
    {
        get => _isFinished;
        set => _isFinished = value;
    }

    public int Score1 { get; set; }
    public int Score2 { get; set; }
    public bool Done1 { get; set; }            // player 1 has crashed and reported
    public bool Done2 { get; set; }
    public int Survival1 { get; set; }
    public int Survival2 { get; set; }

    public ActiveMatch(string matchId, string player1, string player2, int seed)
    {
        MatchId = matchId;
        Player1 = player1;
        Player2 = player2;
        Seed = seed;
    }

    public bool BothDone => Done1 && Done2;

    public bool IsPlayer1(string username) => Same(username, Player1);

    public string OpponentOf(string username) => IsPlayer1(username) ? Player2 : Player1;

    // A score can only go up (protects against late or out-of-order messages).
    public void SetScore(string username, int score)
    {
        if (IsPlayer1(username))
        {
            if (score > Score1) Score1 = score;
        }
        else
        {
            if (score > Score2) Score2 = score;
        }
    }

    private static bool Same(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
