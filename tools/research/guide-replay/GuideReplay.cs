using System.Collections.Concurrent;
using System.Numerics;
using Poe2Accessibility.Services;

/// <summary>
///     Replays the exploring guide (Beacon.ExploreOn) on walkable grids the dev command `terrain` dumped, with a player who
///     follows the route, walks on past each goal and stops to fight now and then. Compares hand-over rules (README.md).
/// </summary>
public static class GuideReplay
{
    private const float Cell = 250f / 23f;                                  // world units a grid cell
    private const float Apart = 2 * ExplorationMap.SeenRadiusCells;          // Beacon.ApartCells
    private const float ExploreOn = ExplorationMap.SeenRadiusCells / 2;      // Beacon.ExploreOnCells
    private const float Speed = 32f;                                         // cells a second, measured in the logs
    private const int MaxUnexplored = 8;                                     // EntityCatalog.MaxUnexplored

    private static readonly string[] Rules = { "before", "now", "stay", "biglast" };

    private sealed record Result(double Walked, double OverSeen, int Said, int SaidFar, int Silent, int SmallLeft, int NearLeft, int Switches, double SwitchSteps, int Explored, string End);

    public static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("GuideReplay <folder of routed-*.walkable and terrain-*.txt dumps> [stamp ...]");
            return 1;
        }

        if (!Directory.Exists(args[0]))
        {
            Console.Error.WriteLine($"Dump folder not found: {args[0]}");
            return 1;
        }

        string GridPath(string stamp) => Path.Combine(args[0], $"routed-{stamp}.walkable");
        string TerrainPath(string stamp) => Path.Combine(args[0], $"terrain-{stamp}.txt");
        var stamps = args.Length > 1 ? args[1..] : Directory.EnumerateFiles(args[0], "routed-*.walkable")
            .Select(path => Path.GetFileNameWithoutExtension(path)["routed-".Length..])
            .Where(stamp => File.Exists(TerrainPath(stamp))).ToArray();
        if (stamps.Length == 0 || stamps.Any(stamp => !File.Exists(GridPath(stamp)) || !File.Exists(TerrainPath(stamp))))
        {
            Console.Error.WriteLine("Each map needs a matching routed-<stamp>.walkable and terrain-<stamp>.txt in the dump folder.");
            return 1;
        }

        var maps = stamps.Select(stamp => (Stamp: stamp, Grid: File.ReadAllBytes(GridPath(stamp)), Row: RowOf(TerrainPath(stamp)))).ToList();
        var starts = maps.Select(map => Starts(map.Grid, map.Row, 4)).ToList();
        var jobs = (from rule in Rules from m in Enumerable.Range(0, maps.Count) from s in Enumerable.Range(0, 4) from lat in new[] { 100, 250 } select (rule, m, s, lat)).ToList();
        var results = new ConcurrentDictionary<(string, int, int, int), Result>();
        // Heavy: every core but four for 3 to 5 minutes (about 83% of a fast CPU on oasis1701's PC). Not while a game runs.
        var cores = Math.Max(2, Environment.ProcessorCount - 4);
        Console.WriteLine($"Replaying {jobs.Count} explorations on {cores} cores: this takes several minutes and most of the CPU, so close any game first.");
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = cores }, job =>
            results[job] = Run(maps[job.m].Grid, maps[job.m].Row, starts[job.m][job.s], job.lat, job.rule, (job.s * 100) + job.lat));

        Console.WriteLine($"{maps.Count} maps, 4 starts each, searches of 100 and 250 ms: {jobs.Count / Rules.Length} explorations a rule");
        foreach (var rule in Rules)
        {
            var r = results.Where(x => x.Key.Item1 == rule).Select(x => x.Value).ToList();
            Console.WriteLine($"{rule,-8} walked {r.Sum(x => x.Walked):0} steps, {r.Sum(x => x.OverSeen):0} over seen ground; \"Next\" said {r.Sum(x => x.Said)}, " +
                              $"of them over half as far again as the nearest {r.Sum(x => x.SaidFar)}; silent {r.Sum(x => x.Silent)}; small ground left {r.Sum(x => x.SmallLeft)}, " +
                              $"ground under half as far left {r.Sum(x => x.NearLeft)}; branch switches {r.Sum(x => x.Switches)} ({r.Sum(x => x.SwitchSteps):0} steps); " +
                              $"explored {r.Average(x => x.Explored):0.0}%; {string.Join(" ", r.GroupBy(x => x.End).Select(g => $"{g.Key} {g.Count()}"))}");
        }

        return 0;
    }

    private static int RowOf(string terrainText)
    {
        // "# terrain layers around the player at cell (1940, 891), 1208 bytes per row; player = @"
        var line = File.ReadLines(terrainText).First();
        var end = line.IndexOf(" bytes per row", StringComparison.Ordinal);
        return int.Parse(line[(line.LastIndexOf(' ', end - 1) + 1)..end]);
    }

    private static float Steps(float cells) => cells * Cell / 100f;

    private static string KindOf(FrontierPlace place) => place.Size == UnseenSize.Pocket ? ExplorationMap.PocketKind : place.Size == UnseenSize.Small ? ExplorationMap.SmallKind : string.Empty;

    private static bool Walkable(byte[] grid, int row, int x, int y) =>
        x >= 0 && y >= 0 && x < row * 2 && y < grid.Length / row && ((grid[(y * row) + (x / 2)] >> ((x & 1) * 4)) & 15) != 0;

    /// <summary>Cells of the largest walkable ground, at random (seed 7).</summary>
    private static Vector2[] Starts(byte[] grid, int row, int count)
    {
        int width = row * 2, height = grid.Length / row;
        var mark = new int[width * height];
        var queue = new Queue<int>();
        int id = 0, best = 0, bestId = 0;
        for (var c = 0; c < width * height; c++)
        {
            if (mark[c] != 0 || !Walkable(grid, row, c % width, c / width))
            {
                continue;
            }

            id++;
            var size = 0;
            mark[c] = id;
            queue.Enqueue(c);
            while (queue.TryDequeue(out var k))
            {
                size++;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int x = (k % width) + dx, y = (k / width) + dy;
                    if (Walkable(grid, row, x, y) && mark[(y * width) + x] == 0)
                    {
                        mark[(y * width) + x] = id;
                        queue.Enqueue((y * width) + x);
                    }
                }
            }

            (best, bestId) = size > best ? (size, id) : (best, bestId);
        }

        var cells = Enumerable.Range(0, width * height).Where(c => mark[c] == bestId).ToArray();
        var random = new Random(7);
        return Enumerable.Range(0, count).Select(_ => cells[random.Next(cells.Length)]).Select(c => new Vector2(c % width, c / width)).ToArray();
    }

    /// <summary>Each walkable unseen cell's ground: joined by four neighbours without crossing a seen block, as the frontier groups it; 0 for none.</summary>
    private static void Label(int[] labels, byte[] grid, int row, ExplorationMap map, Queue<int> queue)
    {
        int width = row * 2, height = grid.Length / row, bx = (width + 7) / 8, by = (height + 7) / 8;
        var seen = new bool[bx * by];
        for (var y = 0; y < by; y++)
        {
            for (var x = 0; x < bx; x++)
            {
                seen[(y * bx) + x] = map.IsSeen(new Vector2((x * 8) + 4, (y * 8) + 4));
            }
        }

        Array.Clear(labels);
        bool Open(int c) => labels[c] == 0 && !seen[(c / width / 8 * bx) + (c % width / 8)] && Walkable(grid, row, c % width, c / width);
        var id = 0;
        for (var c = 0; c < width * height; c++)
        {
            if (!Open(c))
            {
                continue;
            }

            labels[c] = ++id;
            queue.Enqueue(c);
            while (queue.TryDequeue(out var k))
            {
                foreach (var n in new[] { k % width > 0 ? k - 1 : -1, k % width < width - 1 ? k + 1 : -1, k - width, k + width })
                {
                    if (n >= 0 && n < width * height && Open(n))
                    {
                        labels[n] = id;
                        queue.Enqueue(n);
                    }
                }
            }
        }
    }

    private static int GroundAt(int[] labels, int width, int height, Vector2 cell)
    {
        for (var r = 0; r <= 16; r += 2)
        {
            for (var dy = -r; dy <= r; dy += Math.Max(1, r))
            {
                for (var dx = -r; dx <= r; dx++)
                {
                    int x = (int)cell.X + dx, y = (int)cell.Y + dy;
                    if (x >= 0 && y >= 0 && x < width && y < height && labels[(y * width) + x] != 0)
                    {
                        return labels[(y * width) + x];
                    }
                }
            }
        }

        return 0;
    }

    private static Result Run(byte[] grid, int row, Vector2 pos, long searchMs, string rule, int seed)
    {
        int width = row * 2, height = grid.Length / row;
        var random = new Random(seed);
        var map = new ExplorationMap();
        map.Visit(pos, width, height);
        long now = 0, searchedAt = -999999, restUntil = -999999, asOf = -1, trackedAt = -999999, fightUntil = 0, nextFight = 6000, lastNew = 0;
        (IReadOnlyList<FrontierPlace> Places, ExplorationMap Map, long Done, long At)? search = null;
        IReadOnlyList<FrontierPlace> list = Array.Empty<FrontierPlace>();
        FrontierPlace? target = null;
        List<Vector2>? route = null;
        var step = 0;
        long? goalSeenAt = null;
        var heading = Vector2.Zero;
        var labels = new int[width * height];
        var queue = new Queue<int>();
        var aimGround = 0;
        int said = 0, saidFar = 0, silent = 0, smallLeft = 0, nearLeft = 0, switches = 0, seenBlocks = map.SeenBlocks;
        double walked = 0, overSeen = 0, switchSteps = 0;
        var end = "out of time";

        // EntityCatalog.Unexplored: a search at most every 2 s, resting twice as long as it took; "before" kept the eight best-ranked.
        IReadOnlyList<FrontierPlace> Frontier(ExplorationMap on) =>
            rule == "before" ? on.Frontier(grid, row, pos, 99).Take(MaxUnexplored).ToList() : on.Frontier(grid, row, pos, MaxUnexplored);

        void Aim(FrontierPlace place)
        {
            Label(labels, grid, row, map, queue);
            aimGround = GroundAt(labels, width, height, place.Cell);
            (target, goalSeenAt, step) = (place, null, 0);
            route = RoutePlanner.FindRoute(grid, row, pos, place.Cell, true, out _);
        }

        void Move(Vector2 to, float reach)
        {
            var d = Vector2.Distance(pos, to);
            var moved = Math.Min(d, reach);
            if (d > 0.01f)
            {
                heading = (to - pos) / d;
            }

            pos = d <= reach ? to : pos + (heading * reach);
            walked += moved;
            overSeen += now - lastNew > 600 ? moved : 0;
        }

        for (; now < 2_400_000; now += 16)
        {
            if (now - trackedAt >= 250)
            {
                trackedAt = now;
                map.Visit(pos, width, height);
                (seenBlocks, lastNew) = map.SeenBlocks != seenBlocks ? (map.SeenBlocks, now) : (seenBlocks, lastNew);
            }

            if (search is { } done && now >= done.Done)
            {
                (search, restUntil, asOf, list) = (null, now + (2 * searchMs), done.At, done.Places);
                map.Adopt(done.Map);
            }

            if (search == null && now - searchedAt >= 2000 && now >= restUntil)
            {
                searchedAt = now;
                var snapshot = map.Snapshot();
                search = (Frontier(snapshot), snapshot, now + searchMs, now);
            }

            if (target == null)
            {
                if (asOf < 0)
                {
                    continue;
                }

                var first = list.Where(place => !place.Pocket).ToList();
                if (first.Count == 0)
                {
                    end = "done";
                    break;
                }

                Aim(first.OrderBy(place => ExplorationMap.Rank(KindOf(place))).ThenBy(place => place.Steps).First());
            }

            var reach = Speed * 0.016f;
            if (now >= nextFight)
            {
                (fightUntil, nextFight) = (now + 3000, now + 6000 + random.Next(9000));
            }

            if (now < fightUntil)
            {
                // Three seconds of jostling about, then the way is found again from where the fight left the player.
                var to = pos + new Vector2(random.Next(-9, 10), random.Next(-9, 10));
                if (Walkable(grid, row, (int)to.X, (int)to.Y) && Walkable(grid, row, (int)((to.X + pos.X) / 2), (int)((to.Y + pos.Y) / 2)))
                {
                    Move(to, reach);
                }

                if (now + 16 >= fightUntil)
                {
                    (route, step) = (RoutePlanner.FindRoute(grid, row, pos, target!.Value.Cell, true, out _), 0);
                }
            }
            else if (route != null && step < route.Count)
            {
                while (step < route.Count && Vector2.Distance(pos, route[step]) < 0.6f)
                {
                    step++;
                }

                if (step < route.Count)
                {
                    Move(route[step], reach);
                }
            }
            else if (heading != Vector2.Zero && Walkable(grid, row, (int)(pos + (heading * 2)).X, (int)(pos + (heading * 2)).Y))
            {
                Move(pos + (heading * 2), reach); // walks on the way they were going while the guide works out the next
            }

            // Beacon.ExploreOn: within half a look of the goal, and the goal seen, the next is taken from a search begun since.
            var at = target!.Value.Cell;
            if (Vector2.Distance(pos, at) > ExploreOn || !map.IsSeen(at))
            {
                goalSeenAt = null;
                if (route == null)
                {
                    end = "stuck";
                    break;
                }

                if (step >= route.Count && now >= fightUntil)
                {
                    (route, step) = (RoutePlanner.FindRoute(grid, row, pos, at, true, out var reached), 0);
                    if (!reached)
                    {
                        end = "stuck";
                        break;
                    }
                }

                continue;
            }

            if (goalSeenAt is not { } since)
            {
                (goalSeenAt, searchedAt) = (now, -999999);
                continue;
            }

            if (asOf < since)
            {
                continue;
            }

            var next = Choose(rule, list, at, map, labels, width, height, aimGround, out var hurry);
            if (hurry)
            {
                searchedAt = -999999;
                continue;
            }

            if (next is not { } chosen)
            {
                end = "done";
                break;
            }

            var beside = Vector2.Distance(chosen.Cell, at) <= Apart;
            var fresh = map.Snapshot().Frontier(grid, row, pos, 99).Where(place => !place.Pocket).ToList();
            var walk = fresh.Where(place => Vector2.Distance(place.Cell, chosen.Cell) < 40).Select(place => place.Steps).DefaultIfEmpty(chosen.Steps).First();
            var nearest = fresh.Where(place => ExplorationMap.Rank(KindOf(place)) <= ExplorationMap.Rank(KindOf(chosen))).Select(place => place.Steps).DefaultIfEmpty(int.MaxValue).Min();
            if (beside)
            {
                silent++;
            }
            else
            {
                said++;
                saidFar += nearest * 1.5f < walk && Steps(walk - nearest) > 10 ? 1 : 0;
            }

            smallLeft += Steps(walk) > 25 && fresh.Any(place => place.Size == UnseenSize.Small && place.Steps * 3 < walk) ? 1 : 0;
            nearLeft += Steps(walk) > 25 && fresh.Any(place => place.Steps * 2 < walk) ? 1 : 0;
            if (aimGround != 0 && GroundAt(labels, width, height, chosen.Cell) != aimGround)
            {
                // Other ground taken while larger ground of the stretch the last goal led into is still listed.
                var left = list.Where(place => place.Size >= UnseenSize.Medium && GroundAt(labels, width, height, place.Cell) == aimGround).ToList();
                if (left.Count > 0)
                {
                    switches++;
                    switchSteps += Steps(Math.Max(0, chosen.Steps - left.Min(place => place.Steps)));
                }
            }

            Aim(chosen);
        }

        return new Result(Steps((float)walked), Steps((float)overSeen), said, saidFar, silent, smallLeft, nearLeft, switches, switchSteps, map.ExploredPercent(grid, row, pos) ?? 0, end);
    }

    /// <summary>The place gone on to; <paramref name="hurry"/> when "before" found every place seen and waited for a new search.</summary>
    private static FrontierPlace? Choose(string rule, IReadOnlyList<FrontierPlace> list, Vector2 last, ExplorationMap map, int[] labels, int width, int height, int aimGround, out bool hurry)
    {
        hurry = false;
        var open = list.Where(place => !place.Pocket).ToList();
        if (rule == "now")
        {
            // The mod's own choice (NextGround.Choose), on the places as the scanner would hold them.
            var entries = open.Select((place, i) => new ScanEntry((uint)i, ScanCategory.Unexplored, string.Empty, place.Cell.X, place.Cell.Y, 0, KindOf(place))).ToList();
            var chosen = NextGround.Choose(entries, new TriedBarriers(), entry => Vector2.Distance(new Vector2(entry.WorldX, entry.WorldY), last), Apart, entry => open[(int)entry.Id].Steps);
            return chosen == null ? null : open[(int)chosen.Id];
        }

        if (open.Count == 0)
        {
            return null;
        }

        var best = open.Min(place => ExplorationMap.Rank(KindOf(place)));
        var left = open.Where(place => ExplorationMap.Rank(KindOf(place)) == best).ToList();
        if (rule == "before")
        {
            // Until 2026-12-17: a place whose edge was seen since the search began was dropped.
            left = left.Where(place => !map.IsSeen(place.Cell)).ToList();
            if (left.Count == 0)
            {
                hurry = true;
                return null;
            }
        }
        else if (best == 0)
        {
            var nearest = left.Min(place => place.Steps);
            left.AddRange(open.Where(place => place.Size == UnseenSize.Small && place.Steps <= nearest));
        }

        if (rule == "stay")
        {
            var same = left.Where(place => aimGround != 0 && GroundAt(labels, width, height, place.Cell) == aimGround).ToList();
            left = same.Count > 0 ? same : left;
        }

        var beside = left.Where(place => Vector2.Distance(place.Cell, last) <= Apart).OrderBy(place => Vector2.Distance(place.Cell, last)).ToList();
        if (beside.Count > 0)
        {
            return beside[0];
        }

        return rule == "biglast" ? left.OrderBy(place => place.Size).ThenBy(place => place.Steps).First() : left.OrderBy(place => place.Steps).First();
    }
}
