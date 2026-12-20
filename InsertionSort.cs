namespace FlappyPlane.DSA;

// WHAT IT DOES: Insertion sort. Take one item at a time and slide it left until
//   it sits in the right place among the items already sorted (like sorting
//   playing cards in your hand).
// WHERE IT IS USED: LeaderboardService keeps a sorted list of all single-player
//   scores. When a game finishes, InsertSorted puts the NEW score into that
//   already-sorted list. This is where insertion sort is best.
// HOW TO USE: compare(a, b) returns a NEGATIVE number if a should come before b.
// TIME COMPLEXITY:
//   Sort (whole list): O(n^2) worst/average, O(n) if already sorted
//   InsertSorted (one new item into a sorted list): O(n)
public static class InsertionSort
{
    // Sorts the whole list in place.
    public static void Sort<T>(List<T> items, Comparison<T> compare)
    {
        for (int i = 1; i < items.Count; i++)
        {
            T current = items[i];
            int j = i - 1;

            // Shift bigger items one step right to make room for "current".
            while (j >= 0 && compare(items[j], current) > 0)
            {
                items[j + 1] = items[j];
                j--;
            }
            items[j + 1] = current;
        }
    }

    // Inserts ONE new item into a list that is ALREADY sorted. Returns its index.
    public static int InsertSorted<T>(List<T> sortedList, T newItem, Comparison<T> compare)
    {
        sortedList.Add(newItem);               // put it at the end first
        int position = sortedList.Count - 1;

        // Slide it left while the item before it should come AFTER it.
        while (position > 0 && compare(sortedList[position - 1], newItem) > 0)
        {
            sortedList[position] = sortedList[position - 1];
            position--;
        }
        sortedList[position] = newItem;
        return position;
    }
}
