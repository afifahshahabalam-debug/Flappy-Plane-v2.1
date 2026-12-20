namespace FlappyPlane.DSA;

// WHAT IT DOES: Bubble sort. Repeatedly compare neighbours and swap them if they
//   are in the wrong order. After each pass the biggest remaining item "bubbles"
//   to the end. We stop early if a full pass makes no swaps.
// WHERE IT IS USED: LeaderboardService - the "Sort by name" tab of the GLOBAL board.
// HOW TO USE: compare(a, b) returns a NEGATIVE number if a should come before b.
// TIME COMPLEXITY: O(n^2) worst/average, O(n) best case (already sorted, thanks
//   to the early exit). Sorts in place.
public static class BubbleSort
{
    public static void Sort<T>(List<T> items, Comparison<T> compare)
    {
        for (int pass = 0; pass < items.Count - 1; pass++)
        {
            bool swapped = false;

            // The last "pass" items are already in their final place.
            for (int i = 0; i < items.Count - 1 - pass; i++)
            {
                if (compare(items[i], items[i + 1]) > 0)
                {
                    T temp = items[i];
                    items[i] = items[i + 1];
                    items[i + 1] = temp;
                    swapped = true;
                }
            }

            if (!swapped) break;   // nothing moved, so the list is sorted
        }
    }
}

// WHAT IT DOES: Selection sort. Repeatedly find the smallest item in the unsorted
//   part and swap it to the front of that part.
// WHERE IT IS USED: LeaderboardService - the "Sort by name" tab of the MULTIPLAYER board.
// HOW TO USE: compare(a, b) returns a NEGATIVE number if a should come before b.
// TIME COMPLEXITY: O(n^2) in all cases, but only O(n) swaps. Sorts in place.
public static class SelectionSort
{
    public static void Sort<T>(List<T> items, Comparison<T> compare)
    {
        for (int start = 0; start < items.Count - 1; start++)
        {
            int smallest = start;

            for (int i = start + 1; i < items.Count; i++)
            {
                if (compare(items[i], items[smallest]) < 0)
                {
                    smallest = i;
                }
            }

            if (smallest != start)
            {
                T temp = items[start];
                items[start] = items[smallest];
                items[smallest] = temp;
            }
        }
    }
}
