namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader;

    /// <summary>
    ///     The client's rulesets (<see cref="GameLayout.Rulesets"/>): one object per row of Rulesets.dat that the server keeps told,
    ///     where the Breach's ring, the Expedition's charges and the Trial of Chaos' round live. Found from the exe alone, so every
    ///     step is checked against something already known before it is believed: the session by the area it points back to, a
    ///     ruleset by the name of its row and by the session it points back to, each number by its range.
    /// </summary>
    public sealed class RulesetReader
    {
        /// <summary>A session not found is looked for again this often: the search reads a few hundred pointers.</summary>
        private const int RetryMs = 5000;

        private const int MaxNameChars = 64;

        private const string Part = RulesetSessionSearch.Part;

        /// <summary>Searches of one area that must fail before it speaks against the session's layout: an area just loaded may not hold its session yet.</summary>
        private const int MissesToWitness = 3;

        /// <summary>Times an area's session is looked for where a game update may have moved its fields: each reads a block per pointer of the area.</summary>
        private const int HealTries = 2;

        private readonly LossWitnesses lost = new();
        private int areaMisses;
        private int healTries;
        private bool moved;
        private bool rowMissLogged;
        private int generation = -1;

        /// <summary>More records than this in one vector says the pointers are not a vector's.</summary>
        private const int MaxRecords = 64;

        /// <summary>The records of the last vector refused for being too many, 0 when none was.</summary>
        private long refusedRecords;

        private readonly HostMemoryReader memory;
        private readonly UiElementReader elements;
        private readonly PluginLog log;
        private IntPtr session;
        private IntPtr area;
        private long lastSearch = long.MinValue / 2;
        private bool missLogged;

        public RulesetReader(HostMemoryReader memory, UiElementReader elements, PluginLog log)
        {
            this.memory = memory;
            this.elements = elements;
            this.log = log;
        }

        /// <summary>A new area: its session and rulesets are found afresh.</summary>
        public void Reset()
        {
            (this.session, this.area, this.lastSearch) = (IntPtr.Zero, IntPtr.Zero, long.MinValue / 2);
            (this.areaMisses, this.healTries) = (0, 0);
        }

        /// <summary>The ring of the Breach nearest a place, while one is open; null without one or when its numbers cannot be a ring's.</summary>
        public BreachRing? BreachNear(Vector2 playerGrid)
        {
            BreachRing? nearest = null;
            float? most = this.Find(GameLayout.Rulesets.BreachName) is { } rules && this.memory.TryRead<float>(rules + GameLayout.Rulesets.BreachMost, out var whole) ? whole : null;
            // The vector holds a pointer to each encounter, not the encounters (GameLayout.Rulesets.BreachEncounters).
            foreach (var slot in this.Records(GameLayout.Rulesets.BreachName, GameLayout.Rulesets.BreachEncounters, IntPtr.Size))
            {
                if (!this.memory.TryRead<IntPtr>(slot, out var record) || !this.memory.IsValidAddress(record) ||
                    !this.memory.TryRead<float>(record + GameLayout.Rulesets.BreachFrom, out var from) ||
                    !this.memory.TryRead<float>(record + GameLayout.Rulesets.BreachTo, out var to) ||
                    !this.memory.TryRead<float>(record + GameLayout.Rulesets.BreachDuration, out var duration) ||
                    !this.memory.TryRead<float>(record + GameLayout.Rulesets.BreachElapsed, out var elapsed) ||
                    !this.memory.TryRead<int>(record + GameLayout.Rulesets.BreachCentre, out var x) ||
                    !this.memory.TryRead<int>(record + GameLayout.Rulesets.BreachCentre + sizeof(int), out var y) ||
                    !this.memory.TryRead<byte>(record + GameLayout.Rulesets.BreachState, out var state) ||
                    BreachRings.ValueOf(from, to, duration, elapsed) is not { } value || state is not (1 or 2) || !IsGridCell(x, y))
                {
                    continue; // unread, or a ring not growing: a record kept after its Breach closed is no ring to stand in
                }

                float? secondsLeft = this.memory.TryRead<float>(record + GameLayout.Rulesets.BreachCountdown, out var left) && float.IsFinite(left) && left >= 0f ? left : null;
                var ring = new BreachRing(new Vector2(x, y), value, state, most is { } bar ? BreachRings.PercentOf(value, bar) : null, secondsLeft);
                if (nearest is not { } best || Vector2.Distance(ring.Centre, playerGrid) < Vector2.Distance(best.Centre, playerGrid))
                {
                    nearest = ring;
                }
            }

            return nearest;
        }

        /// <summary>The charges of the Expedition site nearest a place: how many are placed and how many there are; null without one.</summary>
        public (int Placed, int Total)? ExpeditionNear(Vector2 playerGrid)
        {
            (int Placed, int Total)? nearest = null;
            var nearestDistance = float.MaxValue;
            foreach (var record in this.Records(GameLayout.Rulesets.ExpeditionName, GameLayout.Rulesets.ExpeditionSites, GameLayout.Rulesets.ExpeditionStride))
            {
                if (!this.memory.TryRead<byte>(record + GameLayout.Rulesets.ExpeditionTotal, out var total) || total is 0 or > GameLayout.Rulesets.ExpeditionMostCharges ||
                    !this.memory.TryRead<int>(record + GameLayout.Rulesets.ExpeditionPlace, out var x) ||
                    !this.memory.TryRead<int>(record + GameLayout.Rulesets.ExpeditionPlace + sizeof(int), out var y) || !IsGridCell(x, y) ||
                    this.VectorCount(record + GameLayout.Rulesets.ExpeditionPlaced, GameLayout.Rulesets.ExpeditionChargeBytes) is not { } placed || placed > total)
                {
                    continue;
                }

                var distance = Vector2.Distance(new Vector2(x, y), playerGrid);
                if (distance < nearestDistance)
                {
                    (nearest, nearestDistance) = ((placed, total), distance);
                }
            }

            return nearest;
        }

        /// <summary>The Trial of Chaos' ruleset of the area; null outside one. Asked once per poll for the reads below.</summary>
        public IntPtr? Trial() => this.Find(GameLayout.Rulesets.UltimatumName);

        /// <summary>The Trial of Chaos' round, counted from 1, and how many it has; null when the two bytes cannot be that.</summary>
        public (int Round, int Total)? TrialRound(IntPtr rules)
        {
            if (!this.memory.TryRead<byte>(rules + GameLayout.Rulesets.UltimatumRound, out var round) ||
                !this.memory.TryRead<byte>(rules + GameLayout.Rulesets.UltimatumTotal, out var total) ||
                total is 0 or > GameLayout.Rulesets.UltimatumMostRounds || round >= total)
            {
                return null;
            }

            return (round + 1, total);
        }

        /// <summary>
        ///     The Trial of Chaos' round as the game names it: the kind's Id ("Survive") and the objective in the client's language
        ///     ("Sobrevive"); null outside one, or when the pointers do not lead to a kind with a plain Id and a text.
        /// </summary>
        public (IntPtr Room, string Kind, string Text)? TrialObjective(IntPtr rules)
        {
            if (!this.memory.TryRead<IntPtr>(rules + GameLayout.Rulesets.UltimatumRoom, out var room) || !this.memory.IsValidAddress(room) ||
                !this.memory.TryRead<IntPtr>(room + GameLayout.Rulesets.UltimatumRoomType, out var type) || !this.memory.IsValidAddress(type) ||
                !this.memory.TryRead<IntPtr>(type, out var idText) || !this.memory.IsValidAddress(idText) ||
                !this.memory.TryRead<IntPtr>(type + GameLayout.Rulesets.UltimatumTypeText, out var nameText) || !this.memory.IsValidAddress(nameText) ||
                this.elements.ReadUtf16BufferAt(idText, MaxNameChars) is not { Length: > 0 } kind || !kind.All(char.IsAsciiLetterOrDigit) ||
                this.elements.ReadUtf16BufferAt(nameText, MaxTextChars) is not { Length: > 0 } text || text.Any(char.IsControl))
            {
                return null;
            }

            return (room, kind, text);
        }

        private const int MaxTextChars = 120;

        /// <summary>How full the Trial's bar "Challenge Progress" is, 0 to 1, once <see cref="Trial"/> found the ruleset; null when the float cannot be that.</summary>
        public float? TrialProgress() =>
            this.memory.TryRead<float>(this.session + GameLayout.Rulesets.SessionTrialProgress, out var progress) && float.IsFinite(progress) && progress is >= 0f and <= 1f
                ? progress
                : null;

        /// <summary>Research: what was found, for the log and the dev command: the session and the area's rulesets by name.</summary>
        public string Describe()
        {
            if (this.session == IntPtr.Zero)
            {
                return "Rulesets: session not found";
            }

            var present = new List<string>();
            for (var row = 0; row < GameLayout.Rulesets.MostRows; row++)
            {
                if (this.RulesetAt(this.session, row) != null)
                {
                    present.Add(GameIds.Current.RulesetName(row) ?? $"row {row}");
                }
            }

            return $"Rulesets: session 0x{this.session.ToInt64():X}, {present.Count} of this area: {string.Join(", ", present)}";
        }

        /// <summary>
        ///     Research (dev command "rulesets"): where the session is from the game state and from the area, by what a session
        ///     must hold: rulesets that point back to it (+0x48 of each pointer of its array), and the area somewhere near +0x20F0.
        ///     One and two pointers deep; reads tens of thousands of pointers, so only when asked.
        /// </summary>
        public IEnumerable<string> Probe()
        {
            var state = Core.States.InGameStateObject;
            var areaNow = state.CurrentAreaInstance.Address;
            yield return $"Rulesets probe: game state 0x{state.Address.ToInt64():X}, area 0x{areaNow.ToInt64():X}";
            foreach (var (label, root) in new[] { ("game state", state.Address), ("area", areaNow) })
            {
                var block = this.memory.ReadBytes(root, GameLayout.Rulesets.GameStateSearchBytes);
                for (var offset = 0; offset + IntPtr.Size <= block.Length; offset += IntPtr.Size)
                {
                    var first = new IntPtr(BitConverter.ToInt64(block, offset));
                    if (first == IntPtr.Zero || !this.memory.IsValidAddress(first))
                    {
                        continue;
                    }

                    if (this.SessionLike(first, areaNow) is { } direct)
                    {
                        yield return $"Rulesets probe: {label} +0x{offset:X} -> 0x{first.ToInt64():X}: {direct}";
                    }

                    var inner = this.memory.ReadBytes(first, ProbeInnerBytes);
                    for (var deeper = 0; deeper + IntPtr.Size <= inner.Length; deeper += IntPtr.Size)
                    {
                        var second = new IntPtr(BitConverter.ToInt64(inner, deeper));
                        if (second != IntPtr.Zero && second != first && this.memory.IsValidAddress(second) && this.SessionLike(second, areaNow) is { } found)
                        {
                            yield return $"Rulesets probe: {label} +0x{offset:X} -> +0x{deeper:X} -> 0x{second.ToInt64():X}: {found}";
                        }
                    }
                }
            }

            yield return "Rulesets probe: done";
        }

        private const int ProbeInnerBytes = 0x400;
        private const int ProbeAreaSpan = 0x200;

        /// <summary>What makes a pointer a session, or null: how many of its rulesets point back to it, and where it holds the area.</summary>
        private string? SessionLike(IntPtr candidate, IntPtr areaNow)
        {
            var array = this.memory.ReadBytes(candidate + GameLayout.Rulesets.SessionRulesets, GameLayout.Rulesets.MostRows * IntPtr.Size);
            var names = new List<string>();
            for (var row = 0; row * IntPtr.Size + IntPtr.Size <= array.Length; row++)
            {
                var rules = new IntPtr(BitConverter.ToInt64(array, row * IntPtr.Size));
                if (rules != IntPtr.Zero && this.memory.IsValidAddress(rules) &&
                    this.memory.TryRead<IntPtr>(rules + GameLayout.Rulesets.RulesetSession, out var owner) && owner == candidate)
                {
                    names.Add($"{row}={(this.OwnRow(rules) == row ? GameIds.Current.RulesetName(row) ?? "row" : "?")}");
                }
            }

            var around = this.memory.ReadBytes(candidate + GameLayout.Rulesets.SessionArea - (ProbeAreaSpan / 2), ProbeAreaSpan);
            var areaAt = new List<string>();
            for (var offset = 0; offset + IntPtr.Size <= around.Length; offset += IntPtr.Size)
            {
                if (areaNow != IntPtr.Zero && BitConverter.ToInt64(around, offset) == areaNow.ToInt64())
                {
                    areaAt.Add($"+0x{GameLayout.Rulesets.SessionArea - (ProbeAreaSpan / 2) + offset:X}");
                }
            }

            return names.Count == 0 && areaAt.Count == 0
                ? null
                : $"{names.Count} rulesets point back ({string.Join(", ", names.Take(12))}); area held at {(areaAt.Count == 0 ? "nowhere near" : string.Join(", ", areaAt))}";
        }

        /// <summary>The area's stats for the log, once per area: the shown keys with their values, then how many it holds in all; "unread" when a vector does not read.</summary>
        public string AreaStats()
        {
            this.refusedRecords = 0;
            if (this.ShownAreaStats() is not { } shown || this.AllAreaStats() is not { } all)
            {
                return this.refusedRecords > 0 ? $"Area stats: unread, a vector of {this.refusedRecords} pairs is over the {GameLayout.AreaStats.MostPairs} read" : "Area stats: unread";
            }

            var named = shown.Select(pair => $"{GameIds.Current.StatName(pair.Stat) ?? AreaModifiers.Shared.StatId(pair.Stat) ?? "?"} ({pair.Stat}) = {pair.Value}");
            return $"Area stats: {shown.Count} shown{(shown.Count > 0 ? ": " + string.Join(", ", named) : string.Empty)}; {all.Count} in all";
        }

        /// <summary>The value of one of the area's stats by its key, as the game's GetMapStat takes it; 0 when the area lacks it, null when the stats do not read.</summary>
        public int? AreaStat(int key) => this.AllAreaStats() is { } all ? all.GetValueOrDefault(key) : null;

        /// <summary>The stats the HUD's Map Modifiers panel lists, in its order, each with its value; null when the vectors do not read.</summary>
        public List<(int Stat, int Value)>? ShownAreaStats() =>
            this.AreaModifierStats() is var (shown, all) ? shown.Select(key => (key, all.GetValueOrDefault(key))).ToList() : null;

        /// <summary>The keys the Map Modifiers panel lists and all the area's stats, from which it takes each value (0x5906B0); null when a vector does not read.</summary>
        public (List<int> Shown, Dictionary<int, int> All)? AreaModifierStats()
        {
            var areaNow = Core.States.InGameStateObject.CurrentAreaInstance.Address;
            return areaNow != IntPtr.Zero && this.AllAreaStats() is { } all && this.Pairs(areaNow + GameLayout.AreaStats.ShownBegin) is { } shown
                ? (shown.Select(pair => pair.Stat).ToList(), all)
                : null;
        }

        /// <summary>
        ///     The revives the map leaves, as its HUD shows them (one less than the byte the game keeps); null when the session's
        ///     listener does not point back to this area and session.
        /// </summary>
        public int? RevivesLeft()
        {
            var areaNow = Core.States.InGameStateObject.CurrentAreaInstance.Address;
            if (!this.EnsureSession() ||
                !this.memory.TryRead<IntPtr>(this.session + GameLayout.Revives.SessionListeners, out var listeners) || !this.memory.IsValidAddress(listeners) ||
                !this.memory.TryRead<IntPtr>(listeners, out var listener) || !this.memory.IsValidAddress(listener) ||
                !this.memory.TryRead<IntPtr>(listener + GameLayout.Revives.ListenerArea, out var heldArea) || heldArea != areaNow ||
                !this.memory.TryRead<IntPtr>(listener + GameLayout.Revives.ListenerSession, out var heldSession) || heldSession != this.session ||
                !this.memory.TryRead<byte>(listener + GameLayout.Revives.ListenerRevives, out var kept))
            {
                return null;
            }

            return Math.Max(kept - 1, 0);
        }

        private Dictionary<int, int>? AllAreaStats()
        {
            var areaNow = Core.States.InGameStateObject.CurrentAreaInstance.Address;
            return areaNow != IntPtr.Zero && this.Pairs(areaNow + GameLayout.AreaStats.AllContainer + GameLayout.AreaStats.ContainerBegin) is { } pairs
                ? pairs.GroupBy(pair => pair.Stat).ToDictionary(group => group.Key, group => group.First().Value)
                : null;
        }

        /// <summary>The (key, value) pairs of a stats vector whose begin pointer is at <paramref name="vector"/>; null when it does not read as one.</summary>
        private List<(int Stat, int Value)>? Pairs(IntPtr vector)
        {
            if (this.VectorCount(vector, GameLayout.AreaStats.PairBytes, GameLayout.AreaStats.MostPairs) is not { } count ||
                !this.memory.TryRead<IntPtr>(vector, out var first))
            {
                return null;
            }

            var pairs = new List<(int Stat, int Value)>();
            for (var index = 0; index < count; index++)
            {
                if (this.memory.TryRead<int>(first + (index * GameLayout.AreaStats.PairBytes), out var stat) &&
                    this.memory.TryRead<int>(first + (index * GameLayout.AreaStats.PairBytes) + sizeof(int), out var value))
                {
                    pairs.Add((stat, value));
                }
            }

            return pairs;
        }

        private static bool IsGridCell(int x, int y) => x is >= 0 and < GameLayout.Rulesets.MostGridCells && y is >= 0 and < GameLayout.Rulesets.MostGridCells;

        /// <summary>The records of a ruleset's vector; none when the ruleset or the vector does not read as one.</summary>
        private IEnumerable<IntPtr> Records(string ruleset, int vectorOffset, int stride)
        {
            if (this.Find(ruleset) is not { } rules || this.VectorCount(rules + vectorOffset, stride) is not { } count ||
                !this.memory.TryRead<IntPtr>(rules + vectorOffset, out var first))
            {
                yield break;
            }

            for (var index = 0; index < count; index++)
            {
                yield return first + (index * stride);
            }
        }

        /// <summary>How many elements a std::vector holds; null when its two pointers are not a vector of that stride.</summary>
        private int? VectorCount(IntPtr vector, int stride, int most = MaxRecords)
        {
            // A stride the code or an override set to nothing is no stride to divide by.
            if (stride <= 0 || !this.memory.TryRead<IntPtr>(vector, out var first) || !this.memory.TryRead<IntPtr>(vector + IntPtr.Size, out var last))
            {
                return null;
            }

            var bytes = last.ToInt64() - first.ToInt64();
            if (bytes == 0)
            {
                return 0;
            }

            if (bytes < 0 || bytes % stride != 0 || !this.memory.IsValidAddress(first))
            {
                return null;
            }

            if (bytes / stride > most)
            {
                this.refusedRecords = bytes / stride;
                return null;
            }

            return (int)(bytes / stride);
        }

        /// <summary>A ruleset of the area by its name, for a reader of what it holds; null when the area has none.</summary>
        public IntPtr? Ruleset(string name) => this.Find(name);

        /// <summary>
        ///     A ruleset by the name of its Rulesets.dat row: the row's number comes from the game's files (catalog/game-ids.txt),
        ///     else from what the exe of 0.5.5f had, and the object at that place of the session's array must point back to the
        ///     session. Null when the area has none.
        /// </summary>
        private IntPtr? Find(string name)
        {
            if (!this.EnsureSession() || RowOf(name) is not { } row || row < 0 || row >= GameLayout.Rulesets.MostRows)
            {
                return null;
            }

            return this.RulesetAt(this.session, row);
        }

        private static int? RowOf(string name) =>
            GameIds.Current.Ruleset(name) ?? (GameLayout.Rulesets.RowsOfThisBuild.TryGetValue(name, out var row) ? row : null);

        /// <summary>
        ///     The ruleset of a row in a session's array; null when there is none, it does not point back to the session, or
        ///     it does not hold that row's number (the base constructor stores it: 89 59 30).
        /// </summary>
        private IntPtr? RulesetAt(IntPtr owner, int row) => this.BackedAt(owner, row) is { } rules && this.OwnRow(rules) == row ? rules : null;

        /// <summary>What a row of a session's array points at, when it points back to the session.</summary>
        private IntPtr? BackedAt(IntPtr owner, int row) =>
            this.memory.TryRead<IntPtr>(owner + GameLayout.Rulesets.SessionRulesets + (row * IntPtr.Size), out var rules) && this.memory.IsValidAddress(rules) &&
            this.memory.TryRead<IntPtr>(rules + GameLayout.Rulesets.RulesetSession, out var back) && back == owner
                ? rules
                : null;

        /// <summary>The number of the Rulesets.dat row a ruleset says it is of; null when unread.</summary>
        private int? OwnRow(IntPtr rules) => this.memory.TryRead<int>(rules + GameLayout.Rulesets.RulesetRow, out var row) ? row : null;

        /// <summary>How far either side of where a ruleset kept its row's number it is looked for: the rulesets' base is a few fields long.</summary>
        private const int RowReach = 0x20;

        /// <summary>
        ///     Once per area, with its session found: when rulesets point back to it and none holds its row's number where
        ///     measured, the number is looked for near there on all of them, and a session whose rulesets cannot be told apart
        ///     is no session to read from.
        /// </summary>
        private bool RowsRead()
        {
            var backed = Enumerable.Range(0, GameLayout.Rulesets.MostRows).Select(row => (Row: row, Rules: this.BackedAt(this.session, row)))
                .Where(slot => slot.Rules != null).Select(slot => (slot.Row, Rules: slot.Rules!.Value)).ToList();
            if (backed.Count == 0 || backed.Any(slot => this.OwnRow(slot.Rules) == slot.Row))
            {
                return true;
            }

            var measured = GameLayout.Rulesets.RulesetRow;
            if (OffsetSearch.First(measured, RowReach, sizeof(int), at => backed.All(slot => this.memory.TryRead<int>(slot.Rules + at, out var row) && row == slot.Row)) is { } found)
            {
                this.log.Info($"Rulesets: a ruleset's row found again, +0x{measured:X} to +0x{found:X}, on {backed.Count} of this area");
                GameLayout.Rulesets.RulesetRow = found;
                CompatibilityReport.Current?.Moved(Part, measured, found);
                this.moved = true;
                return true;
            }

            if (!this.rowMissLogged)
            {
                this.rowMissLogged = true;
                this.log.Info($"Rulesets: {backed.Count} rulesets point back to the session and none holds its row's number near +0x{measured:X}: they cannot be told apart, nothing is read from them");
            }

            return false;
        }

        /// <summary>Whether the session is known and still the area's; finds it when it is not.</summary>
        private bool EnsureSession()
        {
            var state = Core.States.InGameStateObject;
            var areaNow = state.CurrentAreaInstance.Address;
            if (this.session != IntPtr.Zero && areaNow == this.area && this.PointsBackToArea(this.session, areaNow))
            {
                return true;
            }

            // A new game process is judged afresh: its fields are where they were measured again.
            if ((CompatibilityReport.Current?.Generation ?? 0) is var generation && generation != this.generation)
            {
                (this.generation, this.moved) = (generation, false);
                this.lost.Clear();
            }

            var now = Environment.TickCount64;
            if (areaNow == IntPtr.Zero || now - this.lastSearch < RetryMs)
            {
                return false;
            }

            this.lastSearch = now;
            (this.session, this.area) = (this.SearchSession(state.Address, areaNow), areaNow);

            // Not on the first miss: an area just loaded may not hold its session yet.
            if (this.session == IntPtr.Zero && ++this.areaMisses > 1 && this.healTries < HealTries)
            {
                this.healTries++;
                this.session = this.HealSession(state.Address, areaNow);
            }

            // A session whose rulesets cannot be told apart is as good as none, and counts against the layout as one not found.
            if (this.session != IntPtr.Zero && !this.RowsRead())
            {
                (this.session, this.missLogged) = (IntPtr.Zero, true);
                this.areaMisses++;
            }

            if (this.session == IntPtr.Zero)
            {
                if (!this.missLogged)
                {
                    this.missLogged = true;
                    this.log.Info("Rulesets: no pointer of the area or the game state leads to a session of this area; the Breach's ring, the charges' total and the Trial's round stay unread");
                }

                if (this.areaMisses >= MissesToWitness && this.lost.Against(LossWitnesses.AreaKey(areaNow.ToInt64(), state.CurrentAreaInstance.AreaHash)))
                {
                    CompatibilityReport.Current?.Missing(Part);
                }

                return false;
            }

            this.lost.Clear();
            if (!this.moved)
            {
                CompatibilityReport.Current?.Found(Part);
            }

            this.log.Info(this.Describe());
            return true;
        }

        /// <summary>
        ///     The session when a game update moved what it is known by: of the pointers of the area and of the game state, the
        ///     one to an object that holds the area near where a session did and a ruleset of its own row pointing back
        ///     (<see cref="RulesetSessionSearch"/>). The places are read from there on, and the move is reported.
        /// </summary>
        private IntPtr HealSession(IntPtr gameState, IntPtr areaNow)
        {
            var measured = new RulesetSessionSearch.Places(GameLayout.Rulesets.SessionArea, GameLayout.Rulesets.SessionRulesets, GameLayout.Rulesets.RulesetSession);
            var pointers = new Dictionary<long, long>();
            long PointerAt(long address)
            {
                if (!pointers.TryGetValue(address, out var value))
                {
                    pointers[address] = value = this.memory.TryRead<IntPtr>(new IntPtr(address), out var read) ? read.ToInt64() : 0;
                }

                return value;
            }

            bool Named(long rules, int row) => this.OwnRow(new IntPtr(rules)) == row;

            // One read per candidate for where its pointer to the area may be, and one for its array: the search then reads memory only for the rulesets.
            void Prime(IntPtr from, byte[] block)
            {
                for (var offset = 0; offset + IntPtr.Size <= block.Length; offset += IntPtr.Size)
                {
                    pointers[from.ToInt64() + offset] = BitConverter.ToInt64(block, offset);
                }
            }

            var reach = RulesetSessionSearch.Reach;
            var arrayBytes = (2 * reach) + (GameLayout.Rulesets.MostRows * IntPtr.Size);
            var first = Math.Max(0, measured.Area - reach);
            var areaBytes = measured.Area + reach + IntPtr.Size - first;
            foreach (var candidate in this.SessionCandidates(gameState, areaNow))
            {
                // Few of the area's pointers lead to anything that holds the area this deep: the others cost one read.
                var near = this.memory.ReadBytes(candidate + first, areaBytes);
                if (near.Length < areaBytes || !HoldsPointer(near, areaNow.ToInt64()))
                {
                    continue;
                }

                pointers.Clear();
                Prime(candidate + first, near);
                if (OffsetSearch.First(measured.Area, reach, IntPtr.Size, at => PointerAt(candidate.ToInt64() + at) == areaNow.ToInt64()) is not { } areaAt)
                {
                    continue;
                }

                var array = candidate + Math.Max(0, measured.Rulesets + (areaAt - measured.Area) - reach);
                Prime(array, this.memory.ReadBytes(array, arrayBytes));
                if (RulesetSessionSearch.Of(PointerAt, Named, candidate.ToInt64(), areaNow.ToInt64(), measured, GameLayout.Rulesets.MostRows) is not { } places)
                {
                    continue;
                }

                if (places != measured)
                {
                    this.log.Info($"Rulesets: the session's fields found again: its area +0x{measured.Area:X} to +0x{places.Area:X}, its rulesets +0x{measured.Rulesets:X} to +0x{places.Rulesets:X}, a ruleset's session +0x{measured.Back:X} to +0x{places.Back:X}");

                    // The Trial's bar is a float of the session with nothing of its own to be told by: where the game's code did not
                    // place it, it follows its neighbours when they moved alike (never both: the code's place has the move in it).
                    if (places.Area - measured.Area == places.Rulesets - measured.Rulesets &&
                        GameLayout.Rulesets.SessionTrialProgress == GameLayout.Rulesets.SessionTrialProgressMeasured)
                    {
                        GameLayout.Rulesets.SessionTrialProgress += places.Area - measured.Area;
                    }

                    (GameLayout.Rulesets.SessionArea, GameLayout.Rulesets.SessionRulesets, GameLayout.Rulesets.RulesetSession) = (places.Area, places.Rulesets, places.Back);
                    CompatibilityReport.Current?.Moved(Part, measured.Area, places.Area);
                    this.moved = true;
                }

                return candidate;
            }

            return IntPtr.Zero;
        }

        private static bool HoldsPointer(byte[] block, long value)
        {
            for (var offset = 0; offset + IntPtr.Size <= block.Length; offset += IntPtr.Size)
            {
                if (BitConverter.ToInt64(block, offset) == value)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>What may be the session: where the area and the game state were found to keep it, then every other pointer of either.</summary>
        private IEnumerable<IntPtr> SessionCandidates(IntPtr gameState, IntPtr areaNow)
        {
            var seen = new HashSet<IntPtr> { IntPtr.Zero };
            foreach (var (root, hint) in new[] { (areaNow, GameLayout.Rulesets.AreaSession), (gameState, GameLayout.Rulesets.GameStateSession) })
            {
                if (root != IntPtr.Zero && this.memory.TryRead<IntPtr>(root + hint, out var named) && this.memory.IsValidAddress(named) && seen.Add(named))
                {
                    yield return named;
                }
            }

            foreach (var root in new[] { areaNow, gameState })
            {
                var block = root == IntPtr.Zero ? Array.Empty<byte>() : this.memory.ReadBytes(root, GameLayout.Rulesets.GameStateSearchBytes);
                for (var offset = 0; offset + IntPtr.Size <= block.Length; offset += IntPtr.Size)
                {
                    var candidate = new IntPtr(BitConverter.ToInt64(block, offset));
                    if (this.memory.IsValidAddress(candidate) && seen.Add(candidate))
                    {
                        yield return candidate;
                    }
                }
            }
        }

        private bool PointsBackToArea(IntPtr candidate, IntPtr areaNow) =>
            this.memory.TryRead<IntPtr>(candidate + GameLayout.Rulesets.SessionArea, out var held) && held == areaNow;

        /// <summary>
        ///     The session: where it was found in a running game (the area's +0x5B8), where the exe stores it, else any pointer of
        ///     the area or of the game state whose own pointer to the area is the area the host already reads.
        /// </summary>
        private IntPtr SearchSession(IntPtr gameState, IntPtr areaNow)
        {
            foreach (var (root, hint, label) in new[] { (areaNow, GameLayout.Rulesets.AreaSession, "area"), (gameState, GameLayout.Rulesets.GameStateSession, "game state") })
            {
                if (root != IntPtr.Zero && this.memory.TryRead<IntPtr>(root + hint, out var named) && this.memory.IsValidAddress(named) && this.PointsBackToArea(named, areaNow))
                {
                    return named;
                }
            }

            foreach (var (root, label) in new[] { (areaNow, "area"), (gameState, "game state") })
            {
                var block = root == IntPtr.Zero ? Array.Empty<byte>() : this.memory.ReadBytes(root, GameLayout.Rulesets.GameStateSearchBytes);
                for (var offset = 0; offset + IntPtr.Size <= block.Length; offset += IntPtr.Size)
                {
                    var candidate = new IntPtr(BitConverter.ToInt64(block, offset));
                    if (candidate != IntPtr.Zero && this.memory.IsValidAddress(candidate) && this.PointsBackToArea(candidate, areaNow))
                    {
                        this.log.Info($"Rulesets: session found at {label} +0x{offset:X}, not where it was (area +0x{GameLayout.Rulesets.AreaSession:X})");
                        return candidate;
                    }
                }
            }

            return IntPtr.Zero;
        }
    }
}
