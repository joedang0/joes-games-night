namespace TheHaunting.Game;

/// <summary>A practice round: one short day and night on the real screens, which counts for nothing and uses up no story.</summary>
public partial class GameEngine
{
    /// <summary>One person is banished and one is murdered, and two must be left for the morning to make sense.</summary>
    public const int MinTutorialPlayers = 4;

    public TutorialStep? TutorialStep => State.IsTutorial ? content.Shared.Tutorial.Steps.First(s => s.Phase == State.Phase) : null;

    public string? StartTutorial()
    {
        if (State.Phase != Phase.Lobby)
        {
            return "Finish this game first.";
        }
        if (State.Players.Count < MinTutorialPlayers)
        {
            return $"You need at least {MinTutorialPlayers} players to practise.";
        }
        State.IsTutorial = true;
        State.EpisodeId = State.EpisodeChoice ?? Pick(content.Episodes).Id;
        DealRoles(murderers: 1);
        Enter(Phase.Opening, null);
        return null;
    }

    private void BeginTutorialChallenge()
    {
        State.Round = 1;
        State.Challenge = Challenges.CreateMostLikely(Living.Count(), content.Shared.Tutorial.Questions);
        Enter(Phase.Challenge, 60);
    }

    /// <summary>Somebody always dies, so that everyone sees what happens.</summary>
    private void EnsureTutorialVictim(Player? guard)
    {
        State.VictimId ??= Pick(Living.Where(p => p.Role != Role.Murderer && p.Id != guard?.Night?.TargetId)).Id;
    }

    private void EndTutorial()
    {
        foreach (var player in State.Players)
        {
            player.RoleIsPublic = true;
        }
        Enter(Phase.TutorialEnd, null);
    }
}
