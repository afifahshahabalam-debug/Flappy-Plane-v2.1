namespace FlappyPlane.Models;

// One registered player. This is exactly what is saved in Data/players.json.
public class Player
{
    public string Username { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Best single-player score.
    public int BestScore { get; set; }

    // Single-player games + multiplayer matches.
    public int GamesPlayed { get; set; }

    // Multiplayer results only.
    public int Wins { get; set; }
    public int Losses { get; set; }

    // Returns a copy, so other code can never change our stored player by accident.
    public Player Clone() => (Player)MemberwiseClone();
}
