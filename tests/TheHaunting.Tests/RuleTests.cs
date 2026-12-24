using TheHaunting.Game;

namespace TheHaunting.Tests;

public class RuleTests
{
    private static GameEngine At(Func<GameEngine, bool> wanted, int players = 9, int firstSeed = 1)
    {
        for (var seed = firstSeed; seed < firstSeed + 3000; seed++)
        {
            var engine = Bots.NewEngine(players, seed);
            new Bots(engine, new Random(seed)).PlayUntil(() => wanted(engine) || engine.State.Phase == Phase.Credits);
            if (wanted(engine))
            {
                return engine;
            }
        }
        throw new InvalidOperationException("No game reached that point.");
    }

    private static GameEngine At(Phase phase, int players = 9) => At(e => e.State.Phase == phase, players);

    private static Player With(GameEngine engine, Role role) => engine.Living.First(p => p.Role == role);

    private static void SkipTo(GameEngine engine, Phase phase)
    {
        for (var i = 0; i < 10 && engine.State.Phase != phase; i++)
        {
            Assert.Null(engine.Next());
        }
        Assert.Equal(phase, engine.State.Phase);
    }

    [Fact]
    public void Six_players_cannot_start_and_eleven_cannot_join()
    {
        Assert.NotNull(Bots.NewEngine(6, 1).Next());
        var engine = Bots.NewEngine(9, 1);
        Assert.NotNull(engine.Join("player1").Error);
        Assert.NotNull(engine.Join("  ").Error);
        Assert.NotNull(engine.Join("A name that is far too long").Error);
        Assert.Null(engine.Join("Ten").Error);
        Assert.NotNull(engine.Join("Eleven").Error);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void Between_one_and_three_are_murderers_and_every_count_happens(int players)
    {
        var counts = Enumerable.Range(0, 200).Select(seed =>
        {
            var engine = Bots.NewEngine(players, seed);
            engine.Next();
            Assert.Single(engine.Living, p => p.Role == Role.Guard);
            Assert.Single(engine.Living, p => p.Role == Role.Watcher);
            Assert.Equal(players, engine.Living.Select(p => p.CharacterId).Distinct().Count());
            return engine.Living.Count(p => p.Role == Role.Murderer);
        });
        Assert.Equal([1, 2, 3], counts.Distinct().Order());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void A_victim_dies_unless_protected_or_spared(bool guarded, bool spared)
    {
        var engine = At(e => e.State.Phase == Phase.Night && e.Living.Select(p => p.Role).Distinct().Count() == 4);
        // Whoever won the advert can't be murdered.
        var victim = engine.NightTargets(With(engine, Role.Murderer)).First(p => p.Role == Role.Contestant);
        var guard = With(engine, Role.Guard);
        guard.LastProtectedId = null;
        engine.State.QuietNights = 0;
        engine.State.CallerProtectsId = null;
        engine.State.Challenge!.Answers.Clear();
        foreach (var murderer in engine.Living.Where(p => p.Role == Role.Murderer))
        {
            Assert.Null(engine.SubmitNight(murderer, new NightChoice(spared ? null : victim.Id)));
        }
        if (guarded)
        {
            Assert.Null(engine.SubmitNight(guard, new NightChoice(victim.Id)));
        }
        Assert.Null(engine.Next());
        Assert.True(victim.Alive);
        SkipTo(engine, Phase.Morning);
        Assert.Equal(guarded || spared, victim.Alive);
        Assert.Equal(guarded || spared ? 1 : 0, engine.State.QuietNights);
        if (guarded)
        {
            Assert.DoesNotContain(victim, engine.NightTargets(guard));
        }
    }

    [Fact]
    public void Murderers_cannot_target_each_other()
    {
        var engine = At(e => e.State.Phase == Phase.Night && e.Living.Count(p => p.Role == Role.Murderer) == 2);
        var pair = engine.Living.Where(p => p.Role == Role.Murderer).ToList();
        Assert.NotNull(engine.SubmitNight(pair[0], new NightChoice(pair[1].Id)));
    }

    [Fact]
    public void Catching_the_last_one_early_sometimes_passes_it_on_but_only_once()
    {
        var outcomes = new HashSet<bool>();
        for (var seed = 0; seed < 400; seed++)
        {
            var engine = Bots.NewEngine(9, seed);
            new Bots(engine, new Random(seed)).PlayUntil(() => engine.State.Phase is Phase.Banished or Phase.Credits);
            if (engine.State.Phase == Phase.Credits || engine.Living.Any(p => p.Role == Role.Murderer))
            {
                continue;
            }
            Assert.Null(engine.Next());
            Assert.Equal(engine.State.NewMurdererRecruited, engine.Living.Any(p => p.Role == Role.Murderer));
            outcomes.Add(engine.State.NewMurdererRecruited);
        }
        Assert.Equal(2, outcomes.Count);
    }

    [Fact]
    public void Ties_lead_to_one_revote_and_then_chance()
    {
        var engine = At(Phase.Vote);
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var living = engine.Living.ToList();
            Assert.Null(engine.SubmitVote(living[0], living[1].Id));
            Assert.Null(engine.SubmitVote(living[1], living[0].Id));
            if (attempt == 1)
            {
                Assert.NotNull(engine.SubmitVote(living[2], living[3].Id));
            }
            SkipTo(engine, Phase.VoteReveal);
            Assert.Null(engine.Next());
            Assert.Null(engine.Next());
            Assert.Null(engine.Next());
        }
        Assert.Equal(Phase.Banished, engine.State.Phase);
        Assert.Contains("chance", engine.State.TieBreak);
        Assert.NotNull(engine.State.BanishedId);
    }

    [Fact]
    public void Votes_stop_before_the_deciding_one_until_the_host_presses()
    {
        var engine = At(Phase.VoteReveal);
        while (engine.RevealNext())
        {
        }
        Assert.Equal(engine.State.HoldAt, engine.State.RevealCount);
        Assert.True(engine.State.RevealCount < engine.State.RevealOrder.Count);
        Assert.Null(engine.Next());
        Assert.Equal(engine.State.RevealOrder.Count, engine.State.RevealCount);
        Assert.Equal(Phase.VoteReveal, engine.State.Phase);
    }

    [Fact]
    public void Nobody_voting_banishes_nobody()
    {
        var engine = At(Phase.Vote);
        var living = engine.Living.Count();
        SkipTo(engine, Phase.Banished);
        Assert.Equal(living, engine.Living.Count());
        Assert.Null(engine.State.BanishedId);
    }

    private static void ChooseAll(GameEngine engine, bool end, int dissenters = 0)
    {
        SkipTo(engine, Phase.Choice);
        var living = engine.Living.ToList();
        for (var i = 0; i < living.Count; i++)
        {
            Assert.Null(engine.SubmitChoice(living[i], i < dissenters ? !end : end));
        }
        SkipTo(engine, Phase.ChoiceReveal);
        Assert.Null(engine.Next());
        Assert.Null(engine.Next());
        Assert.Null(engine.Next());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Ending_the_show_together_reveals_who_won(bool murdererRemains)
    {
        var engine = At(e => e.State.Phase == Phase.FinaleIntro && e.Living.Any(p => p.Role == Role.Murderer) == murdererRemains);
        Assert.Contains(engine.State.Players, p => !p.Alive);
        ChooseAll(engine, end: true);
        Assert.Equal(Phase.Credits, engine.State.Phase);
        Assert.Equal(murdererRemains ? Role.Murderer : Role.Contestant, engine.State.Winner);
        Assert.All(engine.State.Players, p => Assert.True(p.RoleIsPublic));
    }

    [Fact]
    public void One_person_wanting_to_go_on_forces_a_banishment_with_a_hidden_role()
    {
        var engine = At(e => e.State.Phase == Phase.FinaleIntro && e.Living.Count() >= 4);
        ChooseAll(engine, end: true, dissenters: 1);
        Assert.Equal(Phase.Vote, engine.State.Phase);
        var living = engine.Living.ToList();
        foreach (var voter in living.Skip(1))
        {
            Assert.Null(engine.SubmitVote(voter, living[0].Id));
        }
        SkipTo(engine, Phase.Banished);
        Assert.False(living[0].Alive);
        Assert.False(living[0].RoleIsPublic);
        Assert.DoesNotContain(engine.State.Script, l => l.Contains(" was "));
        SkipTo(engine, Phase.Debate);
    }

    [Fact]
    public void Ghosts_break_a_tie_in_the_finale()
    {
        var engine = At(e => e.State.Phase == Phase.FinaleIntro && e.Living.Count() == 4);
        ChooseAll(engine, end: false);
        var living = engine.Living.ToList();
        Assert.Null(engine.SubmitVote(living[0], living[1].Id));
        Assert.Null(engine.SubmitVote(living[1], living[0].Id));
        Assert.Null(engine.SubmitVote(engine.State.Players.First(p => !p.Alive), living[1].Id));
        SkipTo(engine, Phase.Banished);
        Assert.Equal(living[1].Id, engine.State.BanishedId);
        Assert.Contains("ghosts", engine.State.TieBreak);
    }

    [Fact]
    public void Two_quiet_nights_bring_the_finale_forward()
    {
        var engine = At(Phase.Night, players: 10);
        engine.State.QuietNights = 1;
        SkipTo(engine, Phase.Morning);
        Assert.Null(engine.Next());
        Assert.Equal(Phase.FinaleIntro, engine.State.Phase);
    }

    [Fact]
    public void Removing_players_at_any_moment_never_breaks_the_game()
    {
        for (var seed = 0; seed < 600; seed++)
        {
            var engine = Bots.NewEngine(7 + seed % 4, seed);
            var random = new Random(seed);
            var bots = new Bots(engine, random);
            engine.Next();
            while (engine.State.Phase != Phase.Credits)
            {
                bots.Act();
                if (random.Next(12) == 0 && engine.Living.Count() > 3)
                {
                    engine.RemovePlayer(engine.Living.ElementAt(random.Next(engine.Living.Count())).Id);
                }
                Assert.Null(engine.Next());
            }
        }
    }

    [Fact]
    public void Pausing_and_adding_time_work_together()
    {
        var engine = At(Phase.Debate);
        engine.TogglePause();
        var paused = engine.SecondsLeft!.Value;
        engine.AddTime(60);
        Assert.Equal(paused + 60, engine.SecondsLeft!.Value, 3);
        engine.TogglePause();
        Assert.InRange(engine.SecondsLeft!.Value, paused + 58, paused + 60);
    }

    [Fact]
    public void The_host_can_pick_the_murderers_and_only_the_tablet_is_told()
    {
        for (var seed = 0; seed < 30; seed++)
        {
            var engine = Bots.NewEngine(8, seed);
            var chosen = engine.State.Players.Skip(seed % 6).Take(1 + seed % 3).Select(p => p.Id).ToList();
            Assert.NotNull(engine.ChooseMurderers([.. engine.State.Players.Take(4).Select(p => p.Id)], null));
            Assert.Null(engine.ChooseMurderers(chosen, null));
            engine.Next();
            Assert.Equal(chosen.Order(), engine.State.Players.Where(p => p.Role == Role.Murderer).Select(p => p.Id).Order());
            Assert.Single(engine.State.Players, p => p.Role == Role.Guard);
            Assert.Single(engine.State.Players, p => p.Role == Role.Watcher);
            Assert.NotNull(engine.ChooseMurderers(chosen, null));
            Assert.Empty(engine.State.MurdererChoiceIds);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void The_host_can_pick_just_the_number_of_murderers(int count)
    {
        var engine = Bots.NewEngine(8, 4);
        Assert.Null(engine.ChooseMurderers([], count));
        engine.Next();
        Assert.Equal(count, engine.State.Players.Count(p => p.Role == Role.Murderer));
    }

    [Fact]
    public void The_host_can_end_the_show_when_nobody_will_agree_to()
    {
        var engine = Bots.NewEngine(8, 3);
        Assert.NotNull(engine.EndShow());
        engine.Next();
        Assert.NotNull(engine.EndShow());
        for (var i = 0; i < 400 && engine.State.Phase != Phase.Choice; i++)
        {
            engine.Next();
        }
        Assert.Equal(Phase.Choice, engine.State.Phase);
        Assert.Null(engine.EndShow());
        Assert.Equal(Phase.Credits, engine.State.Phase);
        Assert.Equal(Role.Murderer, engine.State.Winner);
        Assert.All(engine.State.Players, p => Assert.True(p.RoleIsPublic));
        Assert.NotNull(engine.EndShow());
    }
}