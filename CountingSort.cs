namespace FlappyPlane.DSA;

// One bar of the score distribution chart, e.g. "10-14" has 3 players.
public class ScoreBucket
{
    public string Label { get; set; } = "";
    public int From { get; set; }
    public int To { get; set; }
    public int Count { get; set; }
}

// WHAT IT DOES: Counting sort for whole numbers. Instead of comparing items, it
//   counts how many times each score appears (counts[score]++), then rebuilds
//   the sorted list from those counts. BuildBuckets is the "bucket sort" idea:
//   several neighbouring scores share one counter (for example 5 scores per bucket).
// WHERE IT IS USED: LeaderboardService.GetDistribution - the score distribution
//   chart on the Leaderboard screen and on /dsa-demo.
// TIME COMPLEXITY: O(n + k) where n = number of scores and k = highest score.
//   Extra space O(k). That is why LeaderboardService limits a score to 10000.
public static class CountingSort
{
    // Returns the scores in ASCENDING order. Negative scores are treated as 0.
    public static List<int> Sort(List<int> scores)
    {
        var sorted = new List<int>(scores.Count);
        if (scores.Count == 0) return sorted;

        int max = GetMax(scores);
        int[] counts = new int[max + 1];

        // Step 1: count each score.
        foreach (int score in scores)
        {
            counts[Math.Max(score, 0)]++;
        }

        // Step 2: write each score back as many times as it was counted.
        for (int value = 0; value <= max; value++)
        {
            for (int times = 0; times < counts[value]; times++)
            {
                sorted.Add(value);
            }
        }
        return sorted;
    }

    // Groups scores into buckets of "bucketSize" (0-4, 5-9, 10-14, ...) and counts them.
    public static List<ScoreBucket> BuildBuckets(List<int> scores, int bucketSize)
    {
        if (bucketSize < 1) bucketSize = 1;

        int max = scores.Count == 0 ? 0 : GetMax(scores);
        int bucketCount = max / bucketSize + 1;
        int[] counts = new int[bucketCount];

        foreach (int score in scores)
        {
            int index = Math.Max(score, 0) / bucketSize;   // which bucket does it belong to?
            counts[index]++;
        }

        var buckets = new List<ScoreBucket>();
        for (int i = 0; i < bucketCount; i++)
        {
            int from = i * bucketSize;
            int to = from + bucketSize - 1;
            buckets.Add(new ScoreBucket
            {
                Label = bucketSize == 1 ? $"{from}" : $"{from}-{to}",
                From = from,
                To = to,
                Count = counts[i]
            });
        }
        return buckets;
    }

    private static int GetMax(List<int> scores)
    {
        int max = 0;
        foreach (int score in scores)
        {
            if (score > max) max = score;
        }
        return max;
    }
}
