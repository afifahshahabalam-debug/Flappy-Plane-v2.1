namespace FlappyPlane.DSA;

// WHAT IT DOES: A LIFO stack with a fixed capacity N. When it is full and we Push
//   again, the OLDEST item (the one at the bottom) is dropped, so it always holds
//   "the last N things that happened".
// WHERE IT IS USED: LeaderboardService / MatchService keep the last few finished
//   matches here for the "Recent matches" panel (GET /api/matches/recent).
// TIME COMPLEXITY:
//   Push O(1) normally, O(n) when full (shifting out the oldest)
//   Pop O(1), Peek O(1), IsEmpty O(1), Count O(1), Display O(n)
public class RecentEventsStack<T>
{
    private readonly T[] _items;
    private int _count;

    public RecentEventsStack(int capacity = 10)
    {
        _items = new T[Math.Max(capacity, 1)];
    }

    public int Count => _count;

    public bool IsEmpty() => _count == 0;

    public void Push(T item)
    {
        if (_count == _items.Length)
        {
            // Full: drop the bottom item by shifting everything one step down.
            for (int i = 1; i < _count; i++)
            {
                _items[i - 1] = _items[i];
            }
            _count--;
        }
        _items[_count] = item;
        _count++;
    }

    public T Pop()
    {
        if (IsEmpty()) throw new InvalidOperationException("Stack is empty.");
        _count--;
        T item = _items[_count];
        _items[_count] = default!;
        return item;
    }

    public T Peek()
    {
        if (IsEmpty()) throw new InvalidOperationException("Stack is empty.");
        return _items[_count - 1];
    }

    // Copy of the items, newest (top) first. Does not change the stack.
    public List<T> ToList()
    {
        var list = new List<T>();
        for (int i = _count - 1; i >= 0; i--)
        {
            list.Add(_items[i]);
        }
        return list;
    }

    // Text version for the DSA Showcase page, e.g. "top -> C | B | A".
    public string Display()
    {
        if (IsEmpty()) return "(empty)";
        return "top -> " + string.Join(" | ", ToList());
    }
}
