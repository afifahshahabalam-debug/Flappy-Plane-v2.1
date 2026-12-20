namespace FlappyPlane.Models;

// One finished two-player match. Saved in Data/matches.json.
public class MatchRecord
{
    public string MatchId { get; set; } = "";
    public string Player1 { get; set; } = "";
    public string Player2 { get; set; } = "";
    public int Score1 { get; set; }
    public int Score2 { get; set; }
    public int SurvivalMs1 { get; set; }
    public int SurvivalMs2 { get; set; }

    // Username of the winner, or null if the match was a perfect draw.
    public string? Winner { get; set; }

    // "normal" or "forfeit" (a player disconnected).
    public string EndReason { get; set; } = "normal";
    public DateTime PlayedAt { get; set; } = DateTime.UtcNow;

    // Short text such as "Ali 12-9 Sara". RecentEventsStack.Display() uses this.
    public override string ToString() => $"{Player1} {Score1}-{Score2} {Player2}";
}
