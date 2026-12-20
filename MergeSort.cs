namespace FlappyPlane.DSA;

// WHAT IT DOES: Recursive merge sort. Split the list in half, sort each half
//   (by calling itself), then merge the two sorted halves into one.
// WHERE IT IS USED: LeaderboardService - the global leaderboard sorted by score
//   (highest first). It is stable: players with equal scores keep their order.
// HOW TO USE: compare(a, b) returns a NEGATIVE number if a should come before b.
//   Example for "highest score first":  (a, b) => b.Score.CompareTo(a.Score)
// TIME COMPLEXITY: O(n log n) in best, average and worst case. Extra space O(n).
public static class MergeSort
{
    // Returns a NEW sorted list. The original list is not changed.
    public static List<T> Sort<T>(List<T> items, Comparison<T> compare)
    {
        // Base case: 0 or 1 items are already sorted.
        if (items.Count <= 1) return new List<T>(items);

        int middle = items.Count / 2;
        List<T> left = Sort(items.GetRange(0, middle), compare);
        List<T> right = Sort(items.GetRange(middle, items.Count - middle), compare);

        return Merge(left, right, compare);
    }

    // Merges two already-sorted lists into one sorted list.
    private static List<T> Merge<T>(List<T> left, List<T> right, Comparison<T> compare)
    {
        var result = new List<T>(left.Count + right.Count);
        int i = 0;
        int j = 0;

        while (i < left.Count && j < right.Count)
        {
            // "<= 0" takes from the left on a tie, which keeps the sort stable.
            if (compare(left[i], right[j]) <= 0)
            {
                result.Add(left[i]);
                i++;
            }
            else
            {
                result.Add(right[j]);
                j++;
            }
        }

        // One side is finished; copy whatever is left of the other side.
        while (i < left.Count) { result.Add(left[i]); i++; }
        while (j < right.Count) { result.Add(right[j]); j++; }

        return result;
    }
}
