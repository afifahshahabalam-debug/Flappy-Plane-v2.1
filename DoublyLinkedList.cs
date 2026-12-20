namespace FlappyPlane.DSA;

// One box in the chain. It knows the box before it and the box after it.
public class DoublyNode<T>
{
    public T Value;
    public DoublyNode<T>? Previous;
    public DoublyNode<T>? Next;

    public DoublyNode(T value)
    {
        Value = value;
    }
}

// WHAT IT DOES: A chain of nodes where every node has a Previous and a Next link,
//   so we can walk in BOTH directions.
// WHERE IT IS USED: HistoryService builds one list per player with the newest match
//   at the Head. "Next" moves to an OLDER match, "Previous" to a NEWER one.
//   This powers the Previous / Next buttons on the Profile/History screen.
// TIME COMPLEXITY:
//   InsertAtHead / InsertAtTail O(1)
//   GetNodeAt O(n) (we start from whichever end is closer)
//   Search O(n), Delete O(n), Display O(n), Count O(1)
public class DoublyLinkedList<T>
{
    public DoublyNode<T>? Head { get; private set; }
    public DoublyNode<T>? Tail { get; private set; }
    public int Count { get; private set; }

    public bool IsEmpty() => Count == 0;

    public void InsertAtHead(T value)
    {
        var node = new DoublyNode<T>(value);
        if (Head == null)
        {
            Head = node;
            Tail = node;
        }
        else
        {
            node.Next = Head;
            Head.Previous = node;
            Head = node;
        }
        Count++;
    }

    public void InsertAtTail(T value)
    {
        var node = new DoublyNode<T>(value);
        if (Tail == null)
        {
            Head = node;
            Tail = node;
        }
        else
        {
            node.Previous = Tail;
            Tail.Next = node;
            Tail = node;
        }
        Count++;
    }

    // Lab-style name: Insert adds at the end.
    public void Insert(T value) => InsertAtTail(value);

    // Removes the first node holding this value. Returns false if not found.
    public bool Delete(T value)
    {
        DoublyNode<T>? node = Search(v => EqualityComparer<T>.Default.Equals(v, value));
        if (node == null) return false;

        // Reconnect the neighbours so they skip over this node.
        if (node.Previous != null) node.Previous.Next = node.Next;
        else Head = node.Next;

        if (node.Next != null) node.Next.Previous = node.Previous;
        else Tail = node.Previous;

        Count--;
        return true;
    }

    // Returns the first node whose value satisfies the test, or null.
    public DoublyNode<T>? Search(Func<T, bool> match)
    {
        DoublyNode<T>? current = Head;
        while (current != null)
        {
            if (match(current.Value)) return current;
            current = current.Next;
        }
        return null;
    }

    // Returns the node at a position (0 = Head), or null if out of range.
    // Walks from the nearer end, which is the benefit of having a Previous link.
    public DoublyNode<T>? GetNodeAt(int index)
    {
        if (index < 0 || index >= Count) return null;

        DoublyNode<T>? current;
        if (index <= Count / 2)
        {
            current = Head;
            for (int i = 0; i < index; i++) current = current!.Next;
        }
        else
        {
            current = Tail;
            for (int i = Count - 1; i > index; i--) current = current!.Previous;
        }
        return current;
    }

    // All values from Head to Tail (a copy).
    public List<T> ToList()
    {
        var list = new List<T>();
        DoublyNode<T>? current = Head;
        while (current != null)
        {
            list.Add(current.Value);
            current = current.Next;
        }
        return list;
    }

    // Text version for the DSA Showcase page, e.g. "A <-> B <-> C".
    public string Display()
    {
        if (IsEmpty()) return "(empty)";
        return string.Join(" <-> ", ToList());
    }
}
