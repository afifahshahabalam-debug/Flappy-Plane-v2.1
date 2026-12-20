namespace FlappyPlane.Backend;

// All the "magic numbers" of the game rules in one place.
public static class GameRules
{
    public const int MaxScore = 10000;          // also the size limit for counting sort
    public const int MaxSurvivalMs = 3_600_000; // 1 hour
    public const int CountdownSeconds = 3;      // 3-2-1 before a match
    public const int MatchTimeoutMinutes = 10;  // safety net if a client never reports game over
}
