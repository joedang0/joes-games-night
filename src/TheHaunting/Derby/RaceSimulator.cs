namespace TheHaunting.Derby;

/// <summary>Runs a race, or the rest of one. Everybody has the same chance, whatever they're riding.</summary>
public static class RaceSimulator
{
    public const double Length = 1400;
    public const double TickSeconds = 0.25;
    private const double BaseSpeed = 23;
    private const int MostTicksAfterWinner = 44;
    private const int MostTicks = 800;
    private static readonly string[] Stopping = ["hit", "trip", "geese", "banana", "gag", "deadend"];

    public record Outcome(List<List<double>> Tracks, List<Incident> Incidents, double?[] FinishTimes, List<int> Order);

    /// <param name="from">Where each runner is now.</param>
    /// <param name="startTick">The tick those positions belong to. Anything in race.Incidents that's still going on then carries on.</param>
    public static Outcome Run(Race race, IReadOnlyList<double> from, int startTick, Random random)
    {
        var count = race.Runners.Count;
        var position = from.ToArray();
        var form = Enumerable.Range(0, count).Select(_ => NextGaussian(random) * 0.08).ToArray();
        var finish = new double?[count];
        var tracks = position.Select(p => new List<double> { p }).ToList();
        var happening = race.Incidents.Where(i => i.FromTick <= startTick && i.ToTick > startTick).ToList();
        var incidents = new List<Incident>();
        var surprises = race.Surprises.Where(s => s.At > position.Max()).ToList();
        int? winnerTick = null;

        void Happen(int runner, int fromTick, int ticks, string kind)
        {
            var incident = new Incident(runner, fromTick, fromTick + ticks, kind);
            incidents.Add(incident);
            happening.Add(incident);
        }

        for (var tick = startTick + 1; tick < startTick + MostTicks; tick++)
        {
            var leader = position.Max();
            foreach (var surprise in surprises.Where(s => leader >= s.At).ToList())
            {
                surprises.Remove(surprise);
                Spring(surprise.Kind, tick);
            }
            var average = position.Average(p => Math.Min(p, Length));
            for (var i = 0; i < count; i++)
            {
                if (finish[i] != null)
                {
                    position[i] = Math.Min(position[i] + BaseSpeed * 0.5 * TickSeconds, Length + 60);
                    tracks[i].Add(position[i]);
                    continue;
                }
                form[i] = form[i] * 0.93 + NextGaussian(random) * 0.045;
                var stretch = race.Course[StretchAt(race, position[i])];
                bool Has(string kind) => happening.Any(h => h.RunnerIndex == i && h.Kind == kind && tick >= h.FromTick && tick <= h.ToTick);
                var speed = BaseSpeed * stretch.Speed;
                if (Has("ufo"))
                {
                    // Carried towards the front, and dropped just short of it.
                    speed = Math.Clamp((leader - 6 - position[i]) / 2 + speed, speed, speed * 3.2);
                }
                else
                {
                    // The back of the field gets a little help, which keeps the finish close.
                    var catchUp = Math.Clamp((average - position[i]) * 0.0008, -0.06, 0.1);
                    speed *= Math.Clamp(1 + form[i] + catchUp, 0.6, 1.45);
                    speed *= Stopping.Any(Has) ? 0.1 : Has("rocket") ? 1.8 : Has("boost") || Has("shortcut") ? 1.35 : 1;
                }
                var before = position[i];
                position[i] += speed * TickSeconds;
                if (position[i] >= Length)
                {
                    finish[i] = (tick - 1 + (Length - before) / (position[i] - before)) * TickSeconds;
                    winnerTick ??= tick;
                }
                else
                {
                    Meet(i, before, tick);
                }
                tracks[i].Add(position[i]);
            }
            if (winnerTick != null && (finish.All(f => f != null) || tick - winnerTick >= MostTicksAfterWinner))
            {
                break;
            }
        }
        var order = Enumerable.Range(0, count).OrderBy(i => finish[i] ?? double.MaxValue).ThenByDescending(i => position[i]).ToList();
        return new Outcome(tracks, incidents, finish, order);

        bool IsBusy(int runner, int tick) => happening.Any(h => h.RunnerIndex == runner && h.ToTick >= tick);

        // Whatever is waiting at the place this runner has just reached.
        void Meet(int i, double before, int tick)
        {
            var now = StretchAt(race, position[i]);
            var stretch = race.Course[now];
            if (IsBusy(i, tick))
            {
                return;
            }
            if (stretch.Hazards.Any(h => before < h && position[i] >= h))
            {
                if (random.NextDouble() < 0.24)
                {
                    Happen(i, tick, random.Next(5, 9), "hit");
                }
            }
            else if (StretchAt(race, before) != now)
            {
                if (stretch.Kind == "fork" && random.NextDouble() < 0.45)
                {
                    // Half the speed boost goes to waste for anyone who finds the dead end.
                    var ticks = (int)Math.Ceiling((stretch.End - position[i]) / (BaseSpeed * stretch.Speed * 1.35 * TickSeconds));
                    Happen(i, tick, ticks, "shortcut");
                    if (random.NextDouble() < 0.45)
                    {
                        Happen(i, tick + ticks / 2, random.Next(7, 12), "deadend");
                    }
                }
                else if (stretch.Kind is "straight" or "bends" or "zigzag" or "bumps" or "bridge")
                {
                    var luck = random.NextDouble();
                    if (luck < 0.07)
                    {
                        Happen(i, tick + random.Next(3, 9), random.Next(5, 9), "trip");
                    }
                    else if (luck < 0.17)
                    {
                        Happen(i, tick + random.Next(1, 5), random.Next(6, 12), "boost");
                    }
                }
            }
        }

        void Spring(string kind, int tick)
        {
            var racing = Enumerable.Range(0, count).Where(i => finish[i] == null && !IsBusy(i, tick)).OrderByDescending(i => position[i]).ToList();
            if (racing.Count == 0)
            {
                return;
            }
            // Bananas are for the leaders. Rockets and aliens are for people who need them.
            var third = Math.Max(1, racing.Count / 3);
            var pool = kind is "banana" or "gag" ? racing.Take(third).ToList() : racing.TakeLast(third + 1).ToList();
            var chosen = pool[random.Next(pool.Count)];
            Happen(chosen, tick + 2, kind switch { "ufo" => 16, "rocket" => 12, "gag" => 11, _ => 8 }, kind);
        }
    }

    public static int StretchAt(Race race, double position)
    {
        for (var i = 0; i < race.Course.Count; i++)
        {
            if (position < race.Course[i].End)
            {
                return i;
            }
        }
        return race.Course.Count - 1;
    }

    private static double NextGaussian(Random random) =>
        Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
}
