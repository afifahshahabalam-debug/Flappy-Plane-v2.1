using FlappyPlane.Data;
using FlappyPlane.DSA;
using FlappyPlane.Models;

namespace FlappyPlane.Backend.Services;

// Match history browsing with a DOUBLY LINKED LIST.
// We build the chain with the NEWEST match at the Head:
//   Head (newest) <-> ... <-> Tail (oldest)
// position 0 = newest.  "Next" button = Node.Next = an OLDER match.
//                       "Previous" button = Node.Previous = a NEWER match.
public class HistoryService
{
    private readonly MatchRepository _matches;

    public HistoryService(MatchRepository matches)
    {
        _matches = matches;
    }

    public HistoryResult GetHistory(string username, int position)
    {
        List<MatchRecord> records = _matches.GetForPlayer(username);   // oldest first

        var chain = new DoublyLinkedList<MatchRecord>();
        foreach (MatchRecord record in records)
        {
            chain.InsertAtHead(record);   // each newer match goes in front, so the newest ends up at Head
        }

        if (chain.Count == 0)
        {
            return new HistoryResult(0, 0, false, false, null);
        }

        int index = Math.Clamp(position, 0, chain.Count - 1);
        DoublyNode<MatchRecord>? node = chain.GetNodeAt(index);
        if (node == null)
        {
            return new HistoryResult(0, 0, false, false, null);
        }

        return new HistoryResult(
            index,
            chain.Count,
            node.Previous != null,
            node.Next != null,
            ToView(node.Value, username));
    }

    // Shows the match from this player's point of view ("you" vs "opponent").
    private static HistoryMatchView ToView(MatchRecord m, string username)
    {
        bool isPlayer1 = string.Equals(m.Player1, username, StringComparison.OrdinalIgnoreCase);

        string result;
        if (m.Winner == null) result = "draw";
        else if (string.Equals(m.Winner, username, StringComparison.OrdinalIgnoreCase)) result = "win";
        else result = "loss";

        return new HistoryMatchView(
            m.MatchId,
            isPlayer1 ? m.Player2 : m.Player1,
            isPlayer1 ? m.Score1 : m.Score2,
            isPlayer1 ? m.Score2 : m.Score1,
            isPlayer1 ? m.SurvivalMs1 : m.SurvivalMs2,
            isPlayer1 ? m.SurvivalMs2 : m.SurvivalMs1,
            result,
            m.EndReason,
            m.PlayedAt);
    }
}
