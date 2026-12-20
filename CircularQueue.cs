namespace FlappyPlane.DSA;

// WHAT IT DOES: A FIFO queue stored in an array that "wraps around" (circular).
//   Head moves forward on Dequeue, and new items go at (head + count) % length.
//   It also supports Remove(item), which the normal Queue<T> does not, so a
//   player who presses "Cancel" can leave the waiting room.
// WHERE IT IS USED: MatchmakingService - the waiting room for "Find Match".
// TIME COMPLEXITY:
//   Enqueue O(1) (O(n) only on the rare occasion the array has to grow)
//   Dequeue O(1), Peek O(1), IsEmpty O(1), Count O(1)
//   Contains O(n), Remove O(n)
public class CircularQueue<T>
{
    private T[] _items;
    private int _head;   // index of the front item
    private int _count;  // how many items are stored

    public CircularQueue(int capacity = 16)
    {
        _items = new T[Math.Max(capacity, 2)];
    }

    public int Count => _count;

    public bool IsEmpty() => _count == 0;

    public void Enqueue(T item)
    {
        if (_count == _items.Length) Grow();

        int tail = (_head + _count) % _items.Length;
        _items[tail] = item;
        _count++;
    }

    public T Dequeue()
    {
        if (IsEmpty()) throw new InvalidOperationException("Queue is empty.");

        T item = _items[_head];
        _items[_head] = default!;               // let the garbage collector free it
        _head = (_head + 1) % _items.Length;    // wrap around
        _count--;
        return item;
    }

    public T Peek()
    {
        if (IsEmpty()) throw new InvalidOperationException("Queue is empty.");
        return _items[_head];
    }

    public bool Contains(T item) => IndexOf(item) != -1;

    // Removes the first matching item. Returns false if it was not in the queue.
    public bool Remove(T item)
    {
        int index = IndexOf(item);
        if (index == -1) return false;

        // Shift every later item one step to the left to close the gap.
        for (int i = index; i < _count - 1; i++)
        {
            _items[(_head + i) % _items.Length] = _items[(_head + i + 1) % _items.Length];
        }
        _items[(_head + _count - 1) % _items.Length] = default!;
        _count--;
        return true;
    }

    // Items from front to back (a copy).
    public List<T> ToList()
    {
        var list = new List<T>();
        for (int i = 0; i < _count; i++)
        {
            list.Add(_items[(_head + i) % _items.Length]);
        }
        return list;
    }

    // Text version for the DSA Showcase page, e.g. "front -> Ali -> Sara".
    public string Display()
    {
        if (IsEmpty()) return "(empty)";
        return "front -> " + string.Join(" -> ", ToList());
    }

    // Logical index (0 = front) of the item, or -1.
    private int IndexOf(T item)
    {
        for (int i = 0; i < _count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(_items[(_head + i) % _items.Length], item))
                return i;
        }
        return -1;
    }

    // Double the array size and copy the items in order, so head becomes 0 again.
    private void Grow()
    {
        T[] bigger = new T[_items.Length * 2];
        for (int i = 0; i < _count; i++)
        {
            bigger[i] = _items[(_head + i) % _items.Length];
        }
        _items = bigger;
        _head = 0;
    }
}
