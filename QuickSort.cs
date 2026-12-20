namespace FlappyPlane.DSA;

// WHAT IT DOES: Quick sort with the RIGHTMOST element as the pivot (Lomuto partition).
//   Partition puts every item that belongs before the pivot on its left, then
//   we sort the left part and the right part recursively.
// WHERE IT IS USED: LeaderboardService - the multiplayer leaderboard sorted by wins.
// HOW TO USE: compare(a, b) returns a NEGATIVE number if a should come before b.
// TIME COMPLEXITY: average O(n log n). Worst case O(n^2) (for example when the
//   list is already sorted, because the rightmost pivot is then the biggest item).
//   Sorts IN PLACE, so extra space is only the recursion stack.
public static class QuickSort
{
    // Sorts the given list in place.
    public static void Sort<T>(List<T> items, Comparison<T> compare)
    {
        SortRange(items, 0, items.Count - 1, compare);
    }

    private static void SortRange<T>(List<T> items, int low, int high, Comparison<T> compare)
    {
        if (low >= high) return;   // 0 or 1 item: nothing to do

        int pivotIndex = Partition(items, low, high, compare);
        SortRange(items, low, pivotIndex - 1, compare);
        SortRange(items, pivotIndex + 1, high, compare);
    }

    // Uses items[high] as the pivot. Returns the pivot's final position.
    private static int Partition<T>(List<T> items, int low, int high, Comparison<T> compare)
    {
        T pivot = items[high];
        int boundary = low - 1;   // everything up to here belongs before the pivot

        for (int j = low; j < high; j++)
        {
            if (compare(items[j], pivot) <= 0)
            {
                boundary++;
                Swap(items, boundary, j);
            }
        }

        // Put the pivot just after the "before" group.
        Swap(items, boundary + 1, high);
        return boundary + 1;
    }

    private static void Swap<T>(List<T> items, int a, int b)
    {
        T temp = items[a];
        items[a] = items[b];
        items[b] = temp;
    }
}
