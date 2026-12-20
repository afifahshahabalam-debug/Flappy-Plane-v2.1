namespace FlappyPlane.DSA;

// WHAT IT DOES: Linear search. Look at every item from the start to the end and
//   keep the ones that match. Here "match" means the name CONTAINS the typed text
//   (partial match, ignoring upper/lower case). We use it instead of binary search
//   because a partial match cannot be found by halving the list.
// WHERE IT IS USED: the name search box on the leaderboards and
//   GET /api/players/search.
// TIME COMPLEXITY: O(n * m) where n = number of items and m = length of the text.
//   Simply put: it checks every item once.
public static class LinearSearch
{
    // getName tells us how to read the name out of any kind of item,
    // so this one method works for players and for leaderboard rows.
    public static List<T> SearchByName<T>(List<T> items, Func<T, string> getName, string query)
    {
        var matches = new List<T>();

        // An empty search box means "show everything".
        if (string.IsNullOrWhiteSpace(query))
        {
            matches.AddRange(items);
            return matches;
        }

        string text = query.Trim();
        foreach (T item in items)
        {
            if (getName(item).Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(item);
            }
        }
        return matches;
    }
}
