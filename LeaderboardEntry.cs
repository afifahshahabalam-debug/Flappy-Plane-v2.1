namespace FlappyPlane.Models;

// One row of a leaderboard. The same class is used for both boards:
//   global board      -> Score = the player's best single-player score
//   multiplayer board -> Score = the player's number of wins
// Using one class lets all our sorting and searching code work on both boards.
public class LeaderboardEntry
{
    public string Username { get; set; } = "";
    public int Score { get; set; }
}
