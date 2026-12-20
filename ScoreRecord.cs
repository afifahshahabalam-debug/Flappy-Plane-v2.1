namespace FlappyPlane.Models;

// One finished single-player game. Saved in Data/scores.json.
public class ScoreRecord
{
    public string Id { get; set; } = "";
    public string Username { get; set; } = "";
    public int Score { get; set; }
    public int SurvivalMs { get; set; }
    public DateTime PlayedAt { get; set; } = DateTime.UtcNow;
}
