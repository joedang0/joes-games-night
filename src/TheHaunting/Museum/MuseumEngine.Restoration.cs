using TheHaunting.Game;

namespace TheHaunting.Museum;

/// <summary>Half time: everyone paints something true about themselves, somebody else writes what they think it is, and a third person repaints it from that alone. They all happen at once, so nobody sits waiting.</summary>
public partial class MuseumEngine
{
    /// <summary>With fewer, nobody would have one to vote for that they hadn't had a hand in.</summary>
    public const int MinPlayersForRestoration = 4;
    /// <summary>The painting, what somebody thought it was, and what became of it.</summary>
    public const int RestorationSteps = 3;
    /// <summary>A practice only shows a few, however many were painted.</summary>
    private const int PracticeRestorations = 3;
    private const double PaintSeconds = 60;
    private const double DescribeSeconds = 45;
    private const double WorstVoteSeconds = 40;

    public Restoration? Unveiled => State.Phase == MuseumPhase.Unveil ? State.Restorations.ElementAtOrDefault(State.RestorationIndex) : null;

    public bool IsRestorationShown => State.Phase == MuseumPhase.Unveil && State.Shown >= RestorationSteps;

    private bool IsRestoring => State.Phase is MuseumPhase.Paint or MuseumPhase.Describe or MuseumPhase.Repaint or MuseumPhase.Unveil or MuseumPhase.WorstVote or MuseumPhase.Worst;

    private bool BeginRestoration()
    {
        if (Players.Count < MinPlayersForRestoration || State.Restorations.Count > 0)
        {
            return false;
        }
        var used = new List<string>();
        foreach (var player in Players.OrderBy(_ => random.Next()).ToList())
        {
            var subject = history.Pick(Questions.Paintings, q => "museum:" + q.Text, used, random);
            State.Restorations.Add(new Restoration { Id = GameState.NewId(), PlayerId = player.Id, Name = player.Name, ToThem = subject.ToThem, Text = subject.About(player.Name) });
        }
        MarkUsed(used);
        Enter(MuseumPhase.Paint, PaintSeconds);
        return true;
    }

    /// <summary>The one this player should be working on at the moment, if there is one.</summary>
    public Restoration? RestorationFor(string playerId) => State.Restorations.FirstOrDefault(r => playerId == State.Phase switch
    {
        MuseumPhase.Paint => r.PlayerId,
        MuseumPhase.Describe => r.DescriberId,
        MuseumPhase.Repaint => r.RepainterId,
        _ => null
    });

    /// <summary>What's been handed in for the step we're on.</summary>
    public Answer? PieceNow(Restoration restoration) => State.Phase switch
    {
        MuseumPhase.Paint => restoration.Original,
        MuseumPhase.Describe => restoration.Description,
        MuseumPhase.Repaint => restoration.Repainted,
        _ => null
    };

    private static void SetPiece(Restoration restoration, MuseumPhase phase, Answer? piece)
    {
        switch (phase)
        {
            case MuseumPhase.Paint: restoration.Original = piece; break;
            case MuseumPhase.Describe: restoration.Description = piece; break;
            case MuseumPhase.Repaint: restoration.Repainted = piece; break;
        }
    }

    private string? SubmitPiece(Player player, string id, Answer piece)
    {
        var restoration = RestorationFor(player.Id);
        if (restoration?.Id != id)
        {
            return "Too late, that one has moved on.";
        }
        piece.Id = GameState.NewId();
        piece.AuthorIds = [player.Id];
        SetPiece(restoration, State.Phase, piece);
        State.Names[player.Id] = player.Name;
        return null;
    }

    private string? BeginDescribing()
    {
        if (State.Restorations.Count(r => r.Original != null) < 2)
        {
            return "There aren't enough paintings yet. Wait for some more, or skip the restoration.";
        }
        State.Restorations.RemoveAll(r => r.Original == null);
        HandOut((r, p) => p.Id != r.PlayerId, (r, id) => r.DescriberId = id);
        Enter(MuseumPhase.Describe, DescribeSeconds);
        return null;
    }

    private void BeginRepainting()
    {
        var spare = new Queue<string>(Questions.Guesswork.OrderBy(_ => random.Next()));
        foreach (var restoration in State.Restorations.Where(r => r.Description == null))
        {
            restoration.Description = new Answer { Id = GameState.NewId(), Text = spare.Dequeue() };
        }
        HandOut((r, p) => p.Id != r.PlayerId && p.Id != r.DescriberId, (r, id) => r.RepainterId = id);
        Enter(MuseumPhase.Repaint, PaintSeconds);
    }

    /// <summary>One each, to people who haven't seen it. Tries a few ways round, because the last person can be left with only their own.</summary>
    private void HandOut(Func<Restoration, Player, bool> isAllowed, Action<Restoration, string?> give)
    {
        var best = new Dictionary<string, string>();
        for (var attempt = 0; attempt < 60 && best.Count < State.Restorations.Count; attempt++)
        {
            var free = Players.OrderBy(_ => random.Next()).ToList();
            var chosen = new Dictionary<string, string>();
            foreach (var restoration in State.Restorations.OrderBy(_ => random.Next()))
            {
                if (free.FirstOrDefault(p => isAllowed(restoration, p)) is { } player)
                {
                    chosen[restoration.Id] = player.Id;
                    free.Remove(player);
                }
            }
            best = chosen.Count > best.Count ? chosen : best;
        }
        State.Restorations.ForEach(r => give(r, best.GetValueOrDefault(r.Id)));
    }

    private string? BeginUnveiling()
    {
        if (State.Restorations.All(r => r.Repainted == null))
        {
            return "Nobody has finished repainting yet. Wait for them, or skip the restoration.";
        }
        State.Restorations.RemoveAll(r => r.Repainted == null);
        if (State.IsPractice)
        {
            State.Restorations = State.Restorations.Take(PracticeRestorations).ToList();
        }
        Unveil(0);
        return null;
    }

    private void Unveil(int index)
    {
        State.RestorationIndex = index;
        ShowRestoration(1);
    }

    private void ShowRestoration(int shown)
    {
        State.Shown = shown;
        Enter(MuseumPhase.Unveil, shown >= RestorationSteps ? null : shown == 1 ? 5 : 4.5);
    }

    private void NextUnveiling()
    {
        if (State.RestorationIndex + 1 < State.Restorations.Count)
        {
            Unveil(State.RestorationIndex + 1);
        }
        else if (Players.Any(p => CanJudge(p.Id)) && State.Restorations.Count > 1)
        {
            Enter(MuseumPhase.WorstVote, WorstVoteSeconds);
        }
        else
        {
            FinishRestoration();
        }
    }

    /// <summary>You can vote for what became of your own painting, but not for something you helped to ruin.</summary>
    public static bool HadAHandIn(Restoration restoration, string playerId) => restoration.Description!.AuthorIds.Contains(playerId) || restoration.Repainted!.AuthorIds.Contains(playerId);

    public bool CanJudge(string playerId) => IsHere(playerId) && State.Restorations.Any(r => !HadAHandIn(r, playerId));

    private string? VoteForWorst(Player player, string id)
    {
        var restoration = State.Restorations.FirstOrDefault(r => r.Id == id);
        if (restoration == null || HadAHandIn(restoration, player.Id))
        {
            return "You helped to ruin that one. Pick another.";
        }
        State.WorstVotes[player.Id] = id;
        return null;
    }

    public List<string> VotersFor(Restoration restoration) => State.WorstVotes.Where(v => v.Value == restoration.Id).Select(v => v.Key).ToList();

    /// <summary>Everything with the most votes.</summary>
    public List<Restoration> WorstRestorations() => State.Restorations.Where(r => VotersFor(r).Count > 0 && VotersFor(r).Count == State.Restorations.Max(x => VotersFor(x).Count)).ToList();

    private void JudgeRestorations()
    {
        if (State.WorstVotes.Count == 0)
        {
            FinishRestoration();
            return;
        }
        State.IsRestorationJudged = true;
        Enter(MuseumPhase.Worst, null);
    }

    /// <summary>50 for each vote, to whoever got it wrong and whoever painted the result.</summary>
    public Dictionary<string, int> RestorationPoints() => !State.IsRestorationJudged ? [] : State.Restorations
        .SelectMany(r => r.Description!.AuthorIds.Concat(r.Repainted!.AuthorIds).Select(id => (id, Points: VotersFor(r).Count * 50)))
        .Where(p => p.Points > 0).GroupBy(p => p.id, p => p.Points).ToDictionary(g => g.Key, g => g.Sum());

    private void FinishRestoration()
    {
        if (State.IsPractice)
        {
            Enter(MuseumPhase.Heist, HeistSeconds);
        }
        else
        {
            BeginWriting(2);
        }
    }

    /// <summary>Takes one down. Whoever is still working on it gets another go, and otherwise the whole thing goes.</summary>
    private string? RemovePiece(string answerId)
    {
        var restoration = State.Restorations.FirstOrDefault(r => r.Pieces.Any(p => p.Id == answerId))!;
        if (PieceNow(restoration)?.Id == answerId)
        {
            SetPiece(restoration, State.Phase, null);
            return null;
        }
        if (State.Phase is MuseumPhase.WorstVote or MuseumPhase.Worst || State.Phase == MuseumPhase.Unveil && State.Restorations.IndexOf(restoration) <= State.RestorationIndex)
        {
            return "That one is already on show.";
        }
        State.Restorations.Remove(restoration);
        return null;
    }
}
