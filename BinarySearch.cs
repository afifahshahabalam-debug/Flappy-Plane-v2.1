using FlappyPlane.Models;

namespace FlappyPlane.DSA;

// WHAT IT DOES: Binary search on a leaderboard that is ALREADY sorted by score,
//   highest first. We look at the middle entry and throw away the half that cannot
//   contain the score. Because several players can share a score, we keep searching
//   to the LEFT after a match, so we find the FIRST (best) position of that score.
//   Two versions are provided: iterative (a loop) and recursive (calls itself).
// WHERE IT IS USED: LeaderboardService.GetRank - the "My rank" button.
// TIME COMPLEXITY: O(log n) time. Iterative uses O(1) space, recursive O(log n) stack.
public static class BinarySearch
{
    // Returns the index of the first entry with this score, or -1 if none.
    public static int FindFirstIndexIterative(List<LeaderboardEntry> sortedDescending, int score)
    {
        int low = 0;
        int high = sortedDescending.Count - 1;
        int found = -1;

        while (low <= high)
        {
            int middle = low + (high - low) / 2;
            int middleScore = sortedDescending[middle].Score;

            if (middleScore == score)
            {
                found = middle;      // remember it, but keep looking on the left
                high = middle - 1;
            }
            else if (middleScore > score)
            {
                low = middle + 1;    // list is descending, so a smaller score is on the right
            }
            else
            {
                high = middle - 1;
            }
        }
        return found;
    }

    // Same job, written recursively.
    public static int FindFirstIndexRecursive(List<LeaderboardEntry> sortedDescending, int score)
    {
        return Recurse(sortedDescending, score, 0, sortedDescending.Count - 1);
    }

    private static int Recurse(List<LeaderboardEntry> list, int score, int low, int high)
    {
        if (low > high) return -1;   // base case: nothing left to search

        int middle = low + (high - low) / 2;
        int middleScore = list[middle].Score;

        if (middleScore == score)
        {
            // This is a match, but an earlier one may exist on the left.
            int earlier = Recurse(list, score, low, middle - 1);
            return earlier != -1 ? earlier : middle;
        }
        if (middleScore > score)
        {
            return Recurse(list, score, middle + 1, high);
        }
        return Recurse(list, score, low, middle - 1);
    }

    // Rank = position + 1 (so the first place is rank 1). Returns -1 if not found.
    // Players with the same score share the same rank (1, 2, 2, 4 ...).
    public static int GetRank(List<LeaderboardEntry> sortedDescending, int score, bool useRecursive = false)
    {
        int index = useRecursive
            ? FindFirstIndexRecursive(sortedDescending, score)
            : FindFirstIndexIterative(sortedDescending, score);

        return index == -1 ? -1 : index + 1;
    }
}
