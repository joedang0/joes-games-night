namespace TheHaunting.Game;

public class GameHistory
{
    public Dictionary<string, int> Uses { get; set; } = [];
    public string? LastGameId { get; set; }
    public string? LastWinner { get; set; }
    public List<string> LastWinnerNames { get; set; } = [];

    /// <summary>Picks at random from whichever items have been used least, in this game and earlier ones.</summary>
    public T Pick<T>(IEnumerable<T> items, Func<T, string> key, List<string> usedThisGame, Random random)
    {
        var leastUsed = items
            .GroupBy(i => Uses.GetValueOrDefault(key(i)) + usedThisGame.Count(u => u == key(i)))
            .OrderBy(g => g.Key)
            .First()
            .ToArray();
        var chosen = leastUsed[random.Next(leastUsed.Length)];
        usedThisGame.Add(key(chosen));
        return chosen;
    }

    public void Record(GameState state)
    {
        if (state.EpisodeId == null)
        {
            return;
        }
        if (LastGameId != state.GameId)
        {
            LastGameId = state.GameId;
            foreach (var key in state.Used)
            {
                Uses[key] = Uses.GetValueOrDefault(key) + 1;
            }
        }
        if (state.Winner != null)
        {
            LastWinner = state.Winner == Role.Murderer ? "murderers" : "contestants";
            LastWinnerNames = state.Players
                .Where(p => (p.Role == Role.Murderer) == (state.Winner == Role.Murderer))
                .Select(p => p.Name)
                .ToList();
        }
    }
}
