namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     Discoveries (D2R exploration.md): the first time the game shows an exit, a waypoint or checkpoint, or a
    ///     unique monster in this area, it is named after what is being said ("Nueva salida: Sierraclara"; a checkpoint
    ///     by the named place beside it, as on its travel map: "Nuevo punto de control, cerca de Sierraclara") with a
    ///     short sound. What surrounds the player when the area loads is not news (the exit just taken), nor anything
    ///     known when the host starts inside an area; finds in the first seconds wait until the area name has been said.
    ///     So is the place where a quest item carried goes, once near (<see cref="KeyPedestals"/>).
    /// </summary>
    public sealed class DiscoveryNarrator
    {
        private const int PollMs = 500;

        /// <summary>D2R: finds in the first 2.5 s of a level wait until after the area banner.</summary>
        private const int ArrivalMs = 2500;

        /// <summary>Within this distance at arrival: the way back, or where the player stands, not a discovery.</summary>
        private const float ArrivalNearWorld = 800f;

        /// <summary>Nearer than this a find is at the player's place: the chime in the middle, no direction said (as the object sounds).</summary>
        private const float CentreWorld = 150f;

        private readonly EntityCatalog catalog;
        private readonly IAccessibilityOutputService output;
        /// <summary>The discovery chime's glossary key (the game's waypoint sound, its own volume).</summary>
        public const string SoundKey = "discovery";

        private readonly AudioCueService audio;
        private readonly float[]? sound;
        private readonly HashSet<uint> seen = new();

        /// <summary>
        ///     Unique monsters already announced, by name: the Devourer comes back as a new entity each time it emerges and
        ///     after a death ("Jefe a la vista: El devorador" four times in three minutes, 2026-10-24).
        /// </summary>
        private readonly HashSet<string> seenUniques = new(StringComparer.Ordinal);

        /// <summary>
        ///     Exits and waypoints each character was told about, by area, kind, name and place, across sessions:
        ///     walking back into the camp said "New waypoint: Transporter" each time (2026-10-24).
        /// </summary>
        private readonly KnownPlaces knownPlaces;

        /// <summary>The character's name, read once per area (the player entity may not be ready at the reset).</summary>
        private string character = string.Empty;

        private string area = string.Empty;
        private readonly List<ScanEntry> waiting = new();
        private long areaStartedAt = Environment.TickCount64;
        private bool resumed;

        /// <summary>
        ///     A host restart: the first pass in play is what the player already knew, however long a panel kept it
        ///     from running (started with the inventory open, closing it said "New waypoint", 2026-10-24).
        /// </summary>
        private bool resumedBaseline;
        private long lastPoll;

        public DiscoveryNarrator(EntityCatalog catalog, IAccessibilityOutputService output, AudioCueService audio, GameSounds sounds, KnownPlaces knownPlaces)
        {
            this.catalog = catalog;
            this.output = output;
            this.knownPlaces = knownPlaces;
            this.audio = audio;
            this.sound = sounds.Get("waypoint");
        }

        public float Gain { get; set; } = 1f;

        /// <summary>Whether the area is a town or a hideout: its places are the same in every visit, told once for ever.</summary>
        public Func<bool>? InTown { get; set; }

        /// <summary>A new area: nothing discovered yet; resumed when the host started inside it after the player arrived.</summary>
        public void Reset(string area, bool resumed)
        {
            this.area = area;
            this.character = string.Empty;
            this.seen.Clear();
            this.seenUniques.Clear();
            this.waiting.Clear();
            this.areaStartedAt = Environment.TickCount64;
            this.resumed = resumed;
            this.resumedBaseline = resumed;
        }

        /// <summary>Per frame while playing.</summary>
        public void Tick(bool playing)
        {
            var now = Environment.TickCount64;
            if (!playing || now - this.lastPoll < PollMs ||
                !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return;
            }

            this.lastPoll = now;
            if (this.character.Length == 0)
            {
                if (Seats.Followed.TryGetComponent<Player>(out var self) && self.Name.Length > 0)
                {
                    this.character = self.Name;
                }
                else if (now - this.areaStartedAt < ArrivalMs)
                {
                    return; // the name comes with the arrival; without it, places are remembered for this session only
                }
            }

            if ((this.InTown?.Invoke() == true ? string.Empty : this.catalog.InstanceScope()) is not { } scope)
            {
                return; // the scanner is not bound to the instance yet: whose places these are is not known
            }

            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
            var arriving = now - this.areaStartedAt < ArrivalMs || this.resumedBaseline;
            this.resumedBaseline = false;
            var entries = this.catalog.Entries();
            foreach (var entry in entries)
            {
                // A place for the quest item carried is said once near, where the game lights it up, not from as far as it is listed.
                if (entry.Kind == KeyPedestals.HeldKind && !KeyPedestals.IsNews(entry, Vector2.Distance(here, new Vector2(entry.WorldX, entry.WorldY))))
                {
                    continue;
                }

                // A boss room comes from the area's tiles: the arrow the minimap starts pointing with, no entity behind it.
                if (!(EntityCatalog.IsEntity(entry) || entry.Kind == MinimapMarks.BossRoomKind) || !IsDiscovery(entry) || !this.seen.Add(entry.Id) ||
                    (entry.Category == ScanCategory.Enemies ? !this.seenUniques.Add(entry.Name)
                        : !this.knownPlaces.Add(this.character, KnownPlaces.Key(this.area, scope, entry), passing: scope.Length > 0)))
                {
                    continue;
                }

                if (arriving && (this.resumed || Vector2.Distance(here, new Vector2(entry.WorldX, entry.WorldY)) <= ArrivalNearWorld))
                {
                    continue; // the exit just taken, the checkpoint the player stands on; all of it on a host restart
                }

                this.waiting.Add(entry);
            }

            if (arriving || this.waiting.Count == 0)
            {
                return;
            }

            string Near(ScanEntry entry) => entry.Kind == "checkpoint"
                ? MapPlaces.NamedNear(new Vector2(entry.WorldX, entry.WorldY), entries, CheckpointPlaces.NearPlaceWorld)?.Name ?? string.Empty
                : string.Empty;
            // Where each lies, in the scanner's own words (steps, the leg to walk, where it turns) and in the chime's side and
            // height (user 2026-11-11). The straight line alone said "abajo" for the Dreadnought's far boss room, the scanner
            // "izquierda 3, luego arriba a la izquierda" for the near one, both "Sala del jefe" (owner, 2026-11-18).
            Vector2 Offset(ScanEntry entry) => new Vector2(entry.WorldX, entry.WorldY) - here;
            var quest = entries.Where(entry => entry.Category == ScanCategory.Quest).Select(entry => entry.Id).ToHashSet();
            string Named(ScanEntry entry) => entry.Category == ScanCategory.Exits && this.catalog.IsQuestGoal(entry, quest)
                ? Announcements.QuestPlace(Announcements.Discovered(entry, Near(entry)))
                : Announcements.Discovered(entry, Near(entry));
            string Found(ScanEntry entry) => this.catalog.Describe(entry with { Name = Named(entry) });
            // Said once, ever: "Ya no estás enfriado" cut "Nueva salida: Mansión de Ogham" 15 ms in and it was never heard (2026-11-05).
            this.output.Say(SpeechKind.Places, string.Join(". ", this.waiting.Select(Found)), urgent: true);
            if (this.sound != null)
            {
                var first = Offset(this.waiting[0]);
                var (pan, pitch) = ScreenProjection.Voice(player.WorldPosition, first, first.Length(), CentreWorld);
                this.audio.Play(this.sound, pan, pitch, this.Gain, SoundKey);
            }

            this.waiting.Clear();
        }

        private static bool IsDiscovery(ScanEntry entry) =>
            entry.Category is ScanCategory.Exits or ScanCategory.Waypoints or ScanCategory.PointsOfInterest || entry.Kind == KeyPedestals.HeldKind ||
            (entry.Category == ScanCategory.Enemies && entry.Name.EndsWith(Announcements.UniqueRarityWord, StringComparison.Ordinal));
    }
}
