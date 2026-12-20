using FlappyPlane.Models;

namespace FlappyPlane.DSA;

// WHAT IT DOES: A priority queue where the HIGHEST score has the HIGHEST priority.
//   The internal list is always kept in order (best score first), so the item
//   we want next is always at index 0.
// WHERE IT IS USED: LeaderboardService builds one from every player's best score
//   to answer "show me the Top N" quickly. It is also shown on the /dsa-demo page.
// TIME COMPLEXITY:
//   Enqueue  O(n)  (we walk the list to find the right spot - "ordered insertion")
//   Dequeue  O(n)  (removing index 0 shifts the rest of the list)
//   Peek     O(1)
//   GetTopN  O(n)
public class LeaderboardPriorityQueue
{
    private readonly List<LeaderboardEntry> _items = new();

    public int Count => _items.Count;

    public bool IsEmpty() => _items.Count == 0;

    // Ordered insertion: find the first entry with a LOWER score and insert before it.
    // We use >= so that on a tie the player who was added first stays ahead.
    public void Enqueue(LeaderboardEntry entry)
    {
        int position = 0;
        while (position < _items.Count && _items[position].Score >= entry.Score)
        {
            position++;
        }
        _items.Insert(position, entry);
    }

    // Removes and returns the entry with the highest score (null if empty).
    public LeaderboardEntry? Dequeue()
    {
        if (IsEmpty()) return null;
        LeaderboardEntry top = _items[0];
        _items.RemoveAt(0);
        return top;
    }

    // Looks at the highest score without removing it (null if empty).
    public LeaderboardEntry? Peek()
    {
        return IsEmpty() ? null : _items[0];
    }

    // Returns a COPY of the first n entries. The queue itself is not changed.
    public List<LeaderboardEntry> GetTopN(int n)
    {
        int take = Math.Min(Math.Max(n, 0), _items.Count);
        return _items.GetRange(0, take);
    }

    // Text version for the DSA Showcase page, e.g. "Ali(50) -> Sara(40) -> Zain(10)".
    public string Display()
    {
        if (IsEmpty()) return "(empty)";
        return string.Join(" -> ", _items.Select(e => $"{e.Username}({e.Score})"));
    }

    // Copy of all entries in priority order (used by the showcase page).
    public List<LeaderboardEntry> ToList() => new(_items);
}
