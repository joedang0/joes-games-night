namespace TheHaunting.Game;

/// <summary>Puts votes in the most dramatic order without changing the result.</summary>
public static class Suspense
{
    /// <summary>Keeps the front-runners level for as long as the real votes allow, holding back the winner's surplus.</summary>
    public static List<CastVote> Order(IEnumerable<CastVote> shuffledVotes)
    {
        var piles = shuffledVotes
            .GroupBy(v => v.TargetId)
            .OrderBy(g => g.Count())
            .Select(g => (Waiting: new Queue<CastVote>(g), Total: g.Count()))
            .ToList();
        var order = new List<CastVote>();
        while (piles.Any(p => p.Waiting.Count > 0))
        {
            var next = piles.Where(p => p.Waiting.Count > 0).MinBy(p => p.Total - p.Waiting.Count);
            order.Add(next.Waiting.Dequeue());
        }
        return order;
    }

    /// <summary>How many votes can be shown before the one that settles it, or before the last one if it's a tie.</summary>
    public static int VotesBeforeDecision(List<CastVote> order)
    {
        var totals = new Dictionary<string, int>();
        for (var shown = 1; shown <= order.Count; shown++)
        {
            var target = order[shown - 1].TargetId;
            totals[target] = totals.GetValueOrDefault(target) + 1;
            var ranked = totals.Values.OrderDescending().ToList();
            var lead = ranked[0] - (ranked.Count > 1 ? ranked[1] : 0);
            if (lead > order.Count - shown)
            {
                return shown - 1;
            }
        }
        return Math.Max(0, order.Count - 1);
    }
}
