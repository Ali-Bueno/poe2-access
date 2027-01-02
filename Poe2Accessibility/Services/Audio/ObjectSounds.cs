namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     Proximity sounds for things worth walking to (D2R proximity loops): the nearest item, chest or shrine, exit
    ///     or portal, and waypoint or checkpoint on screen each repeat the game's own sound for them (an item its own drop
    ///     sound, <see cref="ItemDropSounds"/>, with a layer over it for a rare, a unique or a quest item), on their side,
    ///     louder and more often as the player gets closer, higher above and lower below, centred when the player stands
    ///     on them. One voice per group so chests and exits stay apart, one per item for the nearest few (several drops
    ///     were heard as one, user 2026-10-24); voices take turns so two never start together. Every breakable in range
    ///     sounds, each with its material's sound (user 2026-10-27), and every chest and searchable body (user 2026-10-28),
    ///     each crowd staggered only among itself. A portal, exit, waypoint, checkpoint or map device plays its idle bed without a
    ///     break instead (user 2026-10-27), louder as the player nears. The Diablo IV set (<see cref="ItemSoundSet"/>) is
    ///     all loops: each item, chest or shrine heard keeps its own voice going, as in D2R; repeating a piece of those
    ///     recordings was heard to stop and start (user 2026-11-04).
    /// </summary>
    public sealed class ObjectSounds
    {
        private const int PollMs = 250;

        /// <summary>
        ///     Heard within about a screen and still on it (user 2026-10-27: it went silent there); this near it slides
        ///     to the centre, or its side would flip with every step over it.
        /// </summary>
        public const float RangeWorld = 1300f;
        private const float CentreWorld = 150f;

        /// <summary>
        ///     The range of what a clock runs against: a room's crystals stand 2000 to 2800 apart (dump 2026-11-07), so past the first the
        ///     next was out of hearing, and the 20 seconds went on finding it (user 2026-11-07).
        /// </summary>
        private const float TimedRangeWorld = 4000f;

        /// <summary>
        ///     The range of a way that opened: it opens in a fight that has carried the player off, and is looked for afterwards
        ///     (user 2026-11-12). Twice the usual range, not measured against a room.
        /// </summary>
        private const float OpenedWayRangeWorld = 2600f;

        /// <summary>
        ///     Repeat interval near / far, and the gain at the edge of the range. Near, often enough that its side stays
        ///     true while walking (1.3 s was heard as misplaced, user 2026-10-26).
        /// </summary>
        private const int NearIntervalMs = 600;
        private const int FarIntervalMs = 3200;
        private const float FarGain = 0.3f;

        /// <summary>Groups never start within this time of each other.</summary>
        private const int GroupGapMs = 220;

        /// <summary>Items heard at once, nearest first, each with its own sound and turn.</summary>
        private const int MaxLootVoices = 4;

        /// <summary>Breakables heard at once, nearest first: all of a room's urns, not only the nearest (user 2026-10-27).</summary>
        private const int MaxBreakableVoices = 12;

        /// <summary>Chests and bodies heard at once, nearest first: they were heard one at a time (user 2026-10-28).</summary>
        private const int MaxChestVoices = 6;

        /// <summary>Shut doors heard at once, nearest first: a hall's two or three, each on its side (a first guess, not heard yet).</summary>
        private const int MaxDoorVoices = 3;

        /// <summary>Powder barrels heard at once, nearest first, the lit ones apart (a first guess, not heard yet).</summary>
        private const int MaxBarrelVoices = 2;

        /// <summary>
        ///     Quest NPCs and objects heard at once per group, nearest first: Qimah's seven Sekhema pillars rang one at a time, the nearest alone
        ///     (the owner, 2026-11-26: "que suenen al mismo tiempo, ya que son varias").
        /// </summary>
        private const int MaxQuestVoices = 8;

        /// <summary>A crowd's voices (chests, breakables) never start within this time of each other, so a cluster is heard as several.</summary>
        private const int CrowdGapMs = 70;

        /// <summary>The layer under the own sound of a rare, unique or quest item.</summary>
        private const float LayerGain = 0.6f;

        private const string LootGroup = "loot";

        /// <summary>The nearest item up close: a rhythm of its own (<see cref="ItemApproach"/>), not a turn with the rest.</summary>
        private const string CloseItemCrowd = "close item";

        /// <summary>
        ///     Each group's members and voices: one voice keeps its turn with the other groups; a crowd of several (chests,
        ///     breakables) staggers only among itself.
        /// </summary>
        private static readonly (string Group, int Voices, Func<ScanEntry, bool> Member)[] Groups =
        {
            (LootGroup, MaxLootVoices, entry => entry.Category == ScanCategory.Items),
            ("chests", MaxChestVoices, entry => entry.Kind is "chest" or "corpse"),
            ("breakables", MaxBreakableVoices, entry => entry.Kind == "breakable"),
            ("shrines", 1, entry => entry.Category == ScanCategory.Chests && entry.Kind is not ("chest" or "corpse" or "breakable")),
            // Expedition's markers are many and silent: none may take the voice of a device that sounds.
            ("encounters", 1, entry => entry.Category == ScanCategory.Encounters && entry.Kind is not (MinimapMarks.RitualDoneKind or LeaguePieces.MarkerKind) &&
                                       SoundKind(entry) != MinimapMarks.QuestObjectKind),
            ("exits", 1, entry => entry.Category == ScanCategory.Exits || entry.Kind == "portal"),
            // Apart: sharing a voice, the nearer checkpoint kept the waypoint silent (the owner, 2026-11-19: the transporter "no tiene").
            ("waypoints", 1, entry => entry.Kind == "waypoint"),
            ("checkpoints", 1, entry => entry.Kind == "checkpoint"),
            ("stashes", 1, entry => entry.Kind == MinimapMarks.StashKind),
            ("wells", 1, entry => entry.Kind == MinimapMarks.WellKind),
            ("benches", 1, entry => entry.Kind == MinimapMarks.BenchKind),
            ("reforging benches", 1, entry => entry.Kind == MinimapMarks.ReforgeKind),
            ("anvils", 1, entry => entry.Kind == MinimapMarks.AnvilKind),
            ("map devices", 1, entry => entry.Kind == MinimapMarks.MapDeviceKind),
            // A sign to read was listed and named but never sounded (user 2026-11-12); one the quest names sounds as a quest object.
            ("signs", 1, entry => entry.Kind == MinimapMarks.SignKind && SoundKind(entry) != MinimapMarks.QuestObjectKind),
            ("opened ways", 1, entry => entry.Kind == OpenedWays.Kind),
            ("lifts", 1, entry => entry.Kind == ChaosTrial.LiftSound),
            ("doors", MaxDoorVoices, entry => SoundKind(entry) == ClosedDoors.Kind),
            // The lit ones apart: an unlit barrel nearer must not take the voice of one about to blow up.
            ("powder barrels", MaxBarrelVoices, entry => entry.Kind == PowderBarrels.Kind),
            ("lit barrels", MaxBarrelVoices, entry => entry.Kind == PowderBarrels.LitKind),
            ("barriers", 1, entry => SoundKind(entry) == CueSynth.BarrierSound),
            ("quests", MaxQuestVoices, entry => entry.Kind == "npc_quest"),
            ("quest objects", MaxQuestVoices, entry => SoundKind(entry) == MinimapMarks.QuestObjectKind),
        };

        private readonly AudioCueService audio;
        private readonly EntityCatalog catalog;
        private readonly GameSounds sounds;
        private readonly ItemDropSounds drops;
        private readonly GameSounds diabloSounds;
        private readonly float[] questRing = CueSynth.Ring(AudioCueService.SampleRate);
        private readonly float[] barrierLoop = CueSynth.BarrierLoop(AudioCueService.SampleRate);
        private readonly Dictionary<string, long> lastPlayed = new();
        private readonly Dictionary<string, (string Crowd, ScanEntry Entry)> nearest = new();
        private readonly Dictionary<string, long> crowdStarted = new();
        private readonly Dictionary<string, AudioCueService.Bed> beds = new();
        private readonly Dictionary<string, HeardLoop> heardBeds = new();
        private readonly List<string> goneBeds = new();
        private long lastPoll;
        private long lastAnyPlayed;
        private long wayOpenedAt = long.MinValue / 2;
        private int lastBench = -1;
        private int lastReforge = -1;
        private int lastAnvil = -1;

        public ObjectSounds(AudioCueService audio, EntityCatalog catalog, GameSounds sounds, ItemDropSounds drops, GameSounds diabloSounds)
        {
            this.audio = audio;
            this.catalog = catalog;
            this.sounds = sounds;
            this.drops = drops;
            this.diabloSounds = diabloSounds;
        }

        public float Gain { get; set; } = 1f;

        /// <summary>Which items sound (<see cref="LootFilter"/> level, settings).</summary>
        public string LootLevel { get; set; } = LootFilter.All;

        /// <summary>The loot sounds chosen (<see cref="ItemSoundSet"/>, settings).</summary>
        public string SoundSet { get; set; } = ItemSoundSet.Game;

        /// <summary>True while loot keeps quiet (a fight, <see cref="FightWatch"/>; what falls quiet: <see cref="FightState.QuietsInFight"/>).</summary>
        public Func<bool> QuietLoot { get; set; } = () => false;

        /// <summary>An entry's sound was played (the tutorial names the camp's way as its sound plays).</summary>
        public Action<ScanEntry>? Sounded { get; set; }

        /// <summary>True while an opened way keeps quiet: the tutorial's barrier and combat lessons are still being said.</summary>
        public Func<bool> QuietOpenedWays { get; set; } = () => false;

        /// <summary>
        ///     What the guide leads to, null for nothing, and whether it is still choosing a Death Crystal: of them, only the one
        ///     it leads to sounds (<see cref="TimedGuide.OnlySounding"/>).
        /// </summary>
        public Func<(uint? Id, bool Choosing)> Guided { get; set; } = () => (null, false);

        /// <summary>
        ///     A way opened just now: its sound once, at once and in full from wherever it stands, whatever else is sounding;
        ///     after it the entry sounds like any other object, by its distance.
        /// </summary>
        public void WayOpened(ScanEntry entry)
        {
            if (this.SoundFor(entry) is not { } samples || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return;
            }

            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
            var (pan, pitch) = ScreenProjection.Voice(player.WorldPosition, new Vector2(entry.WorldX, entry.WorldY) - here, Distance(here, entry), CentreWorld);
            this.audio.Play(samples, pan, pitch, this.Gain, this.SoundKey(entry));
            this.wayOpenedAt = Environment.TickCount64;
        }

        /// <summary>Per frame while playing.</summary>
        public void Tick(bool playing)
        {
            this.heardBeds.Clear();
            // No early return on an empty game set: the Diablo IV loops and the quest ring do not come from the game's files.
            if (!playing || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                // Discard the pre-dialogue selection even if the next game tick precedes the next poll.
                this.lastPoll = long.MinValue / 2;
                this.SetBeds();
                return;
            }

            var now = Environment.TickCount64;
            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
            if (now - this.lastPoll >= PollMs)
            {
                this.lastPoll = now;
                this.nearest.Clear();
                var listed = this.catalog.Entries().Where(EntityCatalog.IsEntity).ToList();
                var wanted = listed.Where(entry => entry.Category == ScanCategory.Quest).Select(entry => entry.Id).ToHashSet();
                var guided = this.Guided();
                var objectives = this.catalog.QuestObjectives();
                var entries = TimedGuide.OnlySounding(listed.Where(entry => entry.Category != ScanCategory.Quest).Select(entry => WhileWanted(entry, wanted, objectives)).ToList(), guided.Id, guided.Choosing);
                var quietLoot = this.QuietLoot();
                var quietWays = this.QuietOpenedWays();
                foreach (var (group, voices, member) in Groups)
                {
                    var first = true;
                    foreach (var entry in entries.Where(member)
                                 .Where(entry => !(quietLoot && FightState.QuietsInFight(entry.Category, entry.Kind)) && !(quietWays && entry.Kind == OpenedWays.Kind) &&
                                                 (group != LootGroup || LootFilter.Allows(this.LootLevel, entry.Loot)))
                                 .Where(entry => Distance(here, entry) <= ReachOf(entry)).Take(voices))
                    {
                        // Items take turns with the other groups, one at a time, so each drop is heard apart.
                        var crowd = group == LootGroup ? (first && Distance(here, entry) <= ItemApproach.RangeWorld ? CloseItemCrowd : string.Empty)
                            : voices > 1 ? group : string.Empty;
                        first = false;
                        this.nearest[voices == 1 ? group : $"{group}:{entry.Id}"] = (crowd, entry);
                    }
                }

                foreach (var gone in this.lastPlayed.Keys.Where(key => !this.nearest.ContainsKey(key)).ToList())
                {
                    this.lastPlayed.Remove(gone);
                }
            }

            foreach (var (group, (crowd, entry)) in this.nearest)
            {
                var distance = Distance(here, entry);
                if (distance > ReachOf(entry) || (entry.Kind == ChaosTrial.LiftSound && distance <= ChaosTrial.LiftZoneWorld))
                {
                    continue; // a lift is silent once the player stands on it (as a boss's shelter once reached)
                }

                var closeness = 1f - Math.Clamp(distance / RangeOf(entry), 0f, 1f);
                var (pan, pitch) = ScreenProjection.Voice(player.WorldPosition, new Vector2(entry.WorldX, entry.WorldY) - here, distance, entry.Category == ScanCategory.Items ? ItemApproach.CentreWorld : CentreWorld);
                var gain = this.Gain * ProximityFade.Gain(distance, RangeOf(entry), FarGain);
                if (SoundKind(entry) == CueSynth.BarrierSound)
                {
                    this.heardBeds[group] = new HeardLoop(this.barrierLoop, CueSynth.BarrierSound, pan, pitch, gain, false);
                    continue;
                }

                if (this.sounds.GetLoop(entry.Kind) is { } idle)
                {
                    this.heardBeds[entry.Kind] = new HeardLoop(idle, entry.Kind, pan, pitch, gain, false);
                    continue;
                }

                if (this.DiabloLoop(entry) is { } loop)
                {
                    this.heardBeds[group] = new HeardLoop(loop, this.SoundKey(entry), pan, ItemSoundSet.LoopPitch(pitch), gain, true);
                    continue;
                }

                var close = crowd == CloseItemCrowd;
                var interval = close ? ItemApproach.IntervalMs(distance) : FarIntervalMs - (closeness * (FarIntervalMs - NearIntervalMs));
                if (now - (close ? this.lastAnyPlayed : this.crowdStarted.GetValueOrDefault(CloseItemCrowd)) < CrowdGapMs)
                {
                    continue;
                }

                if (crowd.Length > 0 ? now - this.crowdStarted.GetValueOrDefault(crowd) < CrowdGapMs : now - this.lastAnyPlayed < GroupGapMs)
                {
                    continue;
                }

                // The sound last: asking for one takes a round robin's turn.
                if ((this.lastPlayed.TryGetValue(group, out var last) && now - last < interval) ||
                    (entry.Kind == OpenedWays.Kind && now - this.wayOpenedAt < FarIntervalMs) ||
                    this.SoundFor(entry) is not { } samples)
                {
                    continue;
                }

                this.audio.Play(samples, pan, pitch, gain, this.SoundKey(entry));
                this.Sounded?.Invoke(entry);
                if (this.SoundSet == ItemSoundSet.Game && (entry.QuestMarked && entry.Kind != "npc_quest" ? MinimapMarks.QuestObjectKind : this.Layer(entry.Kind)) is { } key &&
                    this.sounds.Get(key) is { } layer && layer != samples)
                {
                    this.audio.Play(layer, pan, pitch, gain * LayerGain, key);
                }

                this.lastPlayed[group] = now;
                if (crowd.Length > 0)
                {
                    this.crowdStarted[crowd] = now;
                }
                else
                {
                    this.lastAnyPlayed = now;
                }
            }

            this.SetBeds();
        }

        /// <summary>Each loop follows what was heard this frame, kept going while it is; the rest fade out and go.</summary>
        private void SetBeds()
        {
            var power = 0f;
            foreach (var voice in this.heardBeds.Values)
            {
                power += voice.InPile ? voice.Gain * voice.Gain : 0f;
            }

            var pile = ItemSoundSet.PileScale(power, this.Gain);
            foreach (var (key, voice) in this.heardBeds)
            {
                if (!this.beds.TryGetValue(key, out var bed))
                {
                    // From anywhere in the recording: two of one sound must not play in step.
                    bed = this.beds[key] = this.audio.AddBed(voice.Loop, voice.Sound, Random.Shared.Next(voice.Loop.Length));
                }

                bed.Set(voice.Pan, voice.InPile ? voice.Gain * pile : voice.Gain, voice.Pitch);
            }

            this.goneBeds.Clear();
            foreach (var (key, bed) in this.beds)
            {
                if (!this.heardBeds.ContainsKey(key))
                {
                    bed.Stop();
                    this.goneBeds.Add(key);
                }
            }

            foreach (var key in this.goneBeds)
            {
                this.beds.Remove(key);
            }
        }

        /// <summary>The Diablo IV loop of an entry when that set is chosen and has one.</summary>
        private float[]? DiabloLoop(ScanEntry entry) =>
            this.SoundSet == ItemSoundSet.DiabloIV &&
            ItemSoundSet.DiabloIVSample(SoundKind(entry), entry.BaseId, entry.Loot, this.drops.SampleName(entry.BaseId)) is { } sample
                ? this.diabloSounds.GetLoop(sample)
                : null;

        /// <summary>
        ///     An object the quest tracker names sounds as a quest object while it does: the Relic Altar has no quest icon, only
        ///     "Coloca tu barya en el Altar de reliquias" (user 2026-11-07). Characters and enemies have their own cues. An
        ///     encounter named by its other title (<see cref="ScanEntry.Subject"/>) drops its league voice for it: Act 3's
        ///     Ancient Beacons, Vaal Beacons by their own (owner, 2026-11-18).
        /// </summary>
        private static ScanEntry WhileWanted(ScanEntry entry, HashSet<uint> wanted, IReadOnlyList<string> objectives) =>
            entry.RingsForQuest(wanted.Contains(entry.Id), objectives) ? entry with { Kind = "npc_quest" } :
            entry.Category is ScanCategory.Objects or ScanCategory.Encounters && wanted.Contains(entry.Id) &&
            (entry.Sound.Length == 0 || (entry.Category == ScanCategory.Encounters && entry.Subject.Length > 0)) &&
            entry.Kind is not MinimapMarks.RitualDoneKind and not "ritual" && !MinimapMarks.IsService(entry.Kind)
                ? entry with { Sound = MinimapMarks.QuestObjectKind }
                : entry;

        private static float RangeOf(ScanEntry entry) => entry.Timed ? TimedRangeWorld : entry.Kind == OpenedWays.Kind ? OpenedWayRangeWorld : RangeWorld;

        private static float ReachOf(ScanEntry entry) => RangeOf(entry) + ProximityFade.TailWorld;

        /// <summary>The kind an entry sounds as: a barrier keeps its own for the guide, and sounds as a quest object or a door to open; a lever as a quest object.</summary>
        private static string SoundKind(ScanEntry entry) =>
            entry.Sound is MinimapMarks.QuestObjectKind or ClosedDoors.Kind or CueSynth.BarrierSound ||
            (entry.Sound.StartsWith(LeaguePieces.SoundPrefix, StringComparison.Ordinal) && entry.Kind is "encounter" or "chest")
                ? entry.Sound
                : entry.Kind;

        private float[]? SoundFor(ScanEntry entry) => this.drops.For(entry.BaseId) ?? SoundKind(entry) switch
        {
            "gold" => this.sounds.Get("gold"),
            "currency" => this.sounds.Get("currency"),
            "quest" or MinimapMarks.QuestObjectKind => this.sounds.Get("quest_item"),
            "rare" or "unique" => this.sounds.Get(this.Layer(entry.Kind)!),
            "chest" => this.sounds.Get("chest"),
            "corpse" => (entry.Sound.Length > 0 ? this.sounds.Get($"{GameSounds.BreakableFolder}/{entry.Sound}") : null) ?? this.sounds.Get(GameSounds.Corpse) ?? this.sounds.Get("chest"),
            "breakable" => this.sounds.Get($"{GameSounds.BreakableFolder}/{entry.Sound}") ?? this.sounds.Get(GameSounds.BreakableFallback),
            "switch" => this.sounds.Get("switch"),
            "shrine" => this.sounds.Get("shrine"),
            "ritual" => this.sounds.Get("ritual"),
            "portal" => this.sounds.Get("portal"),
            "waypoint" => this.sounds.Get("waypoint"),
            "checkpoint" => this.sounds.Get("checkpoint"),
            MinimapMarks.StashKind => this.sounds.Get(MinimapMarks.StashKind),
            MinimapMarks.WellKind => this.sounds.Get(MinimapMarks.WellKind),
            MinimapMarks.BenchKind => this.sounds.Variant(MinimapMarks.BenchKind, ref this.lastBench),
            MinimapMarks.ReforgeKind => this.sounds.Variant(MinimapMarks.ReforgeKind, ref this.lastReforge),
            MinimapMarks.AnvilKind => this.sounds.Variant(MinimapMarks.AnvilKind, ref this.lastAnvil),
            MinimapMarks.SignKind => this.sounds.Get(MinimapMarks.SignKind),
            OpenedWays.Kind => this.sounds.Get(OpenedWays.Kind),
            ClosedDoors.Kind => this.sounds.Get(ClosedDoors.Kind),
            PowderBarrels.Kind => this.sounds.Get(PowderBarrels.Kind),
            PowderBarrels.LitKind => this.sounds.Get(PowderBarrels.LitKind),
            ChaosTrial.LiftSound => this.sounds.Get(ChaosTrial.LiftSound),
            // A league's own recording; a strongbox is a chest until the sounds are extracted again.
            LeaguePieces.StrongboxSound => this.sounds.Get(LeaguePieces.StrongboxSound) ?? this.sounds.Get("chest"),
            LeaguePieces.AbyssChestSound => this.sounds.Get(LeaguePieces.AbyssChestSound) ?? this.sounds.Get("chest"),
            LeaguePieces.SuppliesChestSound => this.sounds.Get(LeaguePieces.SuppliesChestSound) ?? this.sounds.Get("chest"),
            LeaguePieces.NotableChestSound => this.sounds.Get(LeaguePieces.NotableChestSound) ?? this.sounds.Get("chest"),
            var league when league.StartsWith(LeaguePieces.SoundPrefix, StringComparison.Ordinal) => this.sounds.Get(league),
            "npc_quest" => this.questRing,
            "exit" => this.sounds.Get("exit"),
            _ => entry.Category == ScanCategory.Items ? this.sounds.Get("item") : null,
        };

        /// <summary>
        ///     The sound laid over an item's own to mark it: a rare's, a unique's (the rare one until its own is extracted) or
        ///     the quest sound, which told a quest item from equipment of its shape (user 2026-11-07); null for another kind.
        /// </summary>
        private string? Layer(string kind) => kind switch
        {
            "rare" => "item_rare",
            "unique" => this.sounds.Get("item_unique") != null ? "item_unique" : "item_rare",
            "quest" => "quest_item",
            _ => null,
        };

        /// <summary>The glossary key whose volume the entry's sound follows: an item by its group (a Diablo IV rare or unique by its rarity), the rest by kind.</summary>
        private string SoundKey(ScanEntry entry)
        {
            if (entry.Category != ScanCategory.Items)
            {
                return SoundKind(entry);
            }

            return this.SoundSet == ItemSoundSet.DiabloIV && this.Layer(entry.Kind) is { } layer ? layer : ItemSoundGroup.Of(entry.Kind, entry.BaseId);
        }

        private static float Distance(Vector2 here, ScanEntry entry) => Vector2.Distance(here, new Vector2(entry.WorldX, entry.WorldY));

        /// <summary>A loop heard this frame; one in a pile shares <see cref="ItemSoundSet.PileScale"/> with the others.</summary>
        private readonly record struct HeardLoop(float[] Loop, string Sound, float Pan, float Pitch, float Gain, bool InPile);
    }
}
