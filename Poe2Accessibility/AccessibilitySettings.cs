namespace Poe2Accessibility
{
    using GameReader.Utils;
    using GameReader.Plugin;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Converters;

    /// <summary>
    ///     Persisted plugin settings (config/settings.txt, JSON). Hotkeys are stored by key name so a blind
    ///     user can edit the file directly; it is the only way to change settings.
    ///     The file is re-read automatically when it changes on disk.
    ///     Defaults avoid GameHelper2's own keys (F9 disables all plugin rendering, F10 element finder, F12 main menu).
    /// </summary>
    public sealed class AccessibilitySettings : IPSettings
    {
        public bool SpeechEnabled = true;
        public bool AnnounceGameState = true;
        public bool AnnounceArea = true;
        public bool VerboseLogging = false;

        /// <summary>Language of the mod's own phrases: "auto" follows the game's text language, or a code of <see cref="Localization.Languages"/>.</summary>
        public string Language = "auto";

        [JsonConverter(typeof(StringEnumConverter))]
        public VK DumpUiTreeHotKey = VK.F6;

        [JsonConverter(typeof(StringEnumConverter))]
        public VK RepeatLastHotKey = VK.F7;

        [JsonConverter(typeof(StringEnumConverter))]
        public VK SpeakStatusHotKey = VK.F8;

        /// <summary>Stops the speech at once, like a screen reader's Ctrl; "0" turns it off.</summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public VK StopSpeechHotKey = VK.CONTROL;

        /// <summary>Read texts that appear on screen after the focus moves (tooltips, descriptions).</summary>
        public bool AnnounceAppearingText = true;

        /// <summary>Read new chat lines from NPCs, your character, the system, whispers and party (not global or trade).</summary>
        public bool AnnounceChat = true;

        /// <summary>A video's skip prompt is said and, where the mod has them in the language spoken, its narrator's lines as they are voiced.</summary>
        public bool AnnounceCinematics = true;

        /// <summary>NPC dialogue lines: read unless the game is in English (then voiced, only the speaker is said), always or never.</summary>
        public string ReadDialogueLines = Services.DialogueLines.UnlessEnglish;

        /// <summary>Also read other players' global and trade chat (busy, so off by default).</summary>
        public bool AnnouncePlayerChat;

        /// <summary>Read the whole tooltip when the focus lands on something (items, gems, stats); off = name only, tooltip on request.</summary>
        public bool ReadTooltipsOnFocus = true;

        /// <summary>
        ///     The L3 hold in play next to a ground item the game targets reads that item's tooltip, briefly, instead of the
        ///     screen (the contributor, 2026-12-18); off = the hold reads the screen everywhere. Off by default (the contributor,
        ///     2026-12-19).
        /// </summary>
        public bool GroundItemTooltipOnHold;

        /// <summary>Say the focused control again when a D-pad press moves nothing (a page's only control, the end of a list).</summary>
        public bool RepeatOnBlockedMove = true;

        /// <summary>A soft glassy tone as the cursor lands on an item the stash's or a merchant's search highlights.</summary>
        public bool SearchMatchSound = true;

        /// <summary>Item Inspect Mode: the right stick walks the item and the worn one line by line, and opening it says only who is compared.</summary>
        public bool InspectCompareTable = true;

        /// <summary>L3 is the mod button: tap, double tap and hold read lines, details, hints and the screen.</summary>
        public bool ControllerCommands = true;

        /// <summary>
        ///     The keyboard plays the game as a virtual Xbox 360 pad (needs the ViGEmBus driver) and has direct keys for the mod
        ///     button's gestures; while on, the layout's keys never reach the game, so it stays in controller mode. Ctrl+Shift+Delete
        ///     turns it off and on. Read when the mod starts or this is changed.
        /// </summary>
        public bool KeyboardPad = Services.PrismLibrary.WineVersion() is null;

        /// <summary>
        ///     Keys of the keyboard pad moved from their default, by action name: <c>{"A": "SPACE", "Tap": "F9"}</c>; "None" frees
        ///     an action. The names are <see cref="Services.KeyboardAction"/>'s, the keys <see cref="VK"/>'s (docs/controls.md).
        /// </summary>
        public System.Collections.Generic.Dictionary<string, string> KeyboardKeys = new();

        /// <summary>
        ///     In a hideout's gameplay, where L3 is the game's editor toggle, the left trigger is the mod button
        ///     instead (the core's pad reading feeds it as L3); menus there keep L3. A skill bound to the trigger
        ///     fires on those presses and holding it to scan keeps casting; on by default all the same (the owner, 2026-11-22),
        ///     since nothing in a hideout can hurt and L3 there opens the editor. Off, hideout L3 is as upstream.
        /// </summary>
        public bool TriggerModButtonInHideout = true;

        /// <summary>Say the Hideout Editor opening and closing, and a thing picked up or put down in it.</summary>
        public bool AnnounceHideoutEditor = true;

        /// <summary>Say when life falls below half and below a quarter.</summary>
        public bool AnnounceLowLife = true;

        /// <summary>Say when mana falls below half, a quarter and a tenth.</summary>
        public bool AnnounceLowMana = true;

        /// <summary>Say when the energy shield falls below three quarters, half and a quarter, and when it is gone (a pool of at least a fifth of life).</summary>
        public bool AnnounceEnergyShield = true;

        /// <summary>Say the uses a flask has after each drink ("Frasco de vida menor, 3 usos") and each use it gains, when one runs dry, and a flask put on the belt (D2R belt).</summary>
        public bool AnnounceFlasks = true;

        /// <summary>Say a boss's life as it falls past 75, 50, 40, 30, 20, 10 and 5 percent, and its defeat.</summary>
        public bool AnnounceBossLife = true;

        /// <summary>A rising whoosh on the side of a rare or unique monster that starts an attack aimed at you, in reach and on screen: time to dodge.</summary>
        public bool DodgeWarnings = true;

        /// <summary>The dodge warning for every monster's attacks too, not only rares' and uniques': a pack can then warn many times a second.</summary>
        public bool DodgeWarningsAllMonsters = false;

        /// <summary>In a trial (the Sekhemas, the Trial of Chaos) every monster's attacks are warned of whatever the switch above says.</summary>
        public bool DodgeWarningsAllMonstersInTrials = true;

        /// <summary>Parry (buckler, targe or two swords): a reverse hit that swells in and stops dead on the moment to press Parry before a blow you can parry.</summary>
        public bool ParryCues = true;

        /// <summary>An extra cue (two low brass stabs) at the wind-up of a rare's or unique's attack that cannot be blocked: dodge it, a shield or a parry will not stop it.</summary>
        public bool UnblockableCues = true;

        /// <summary>Says the name of a rare's or unique's unblockable attack at its wind-up ("Embestida"), with the brass cue.</summary>
        public bool UnblockableNames = true;

        /// <summary>A soft, low pulsing alarm while you stand in harmful ground or an enemy's damaging zone (burning, caustic, a boss's flames); silence means safe ground.</summary>
        public bool HazardAlarm = true;

        /// <summary>Stepping into harmful ground (quicksand, burning ground, a trap's spikes or beam) is said with the way out, and a heartbeat leads to safe ground.</summary>
        public bool HazardWayOut = true;

        /// <summary>Two metal ticks from a trap or harmful ground you are about to walk into: close where the stick points, or right beside you.</summary>
        public bool TrapAheadTicks = true;

        /// <summary>In a boss arena that floods (Mektul's molten gold), where the flood is as it nears you, in steps, and the way out if you step in.</summary>
        public bool FloodWarnings = true;

        /// <summary>In Stealth, a blade drawn from the side of the enemy nearest to detecting you, quicker and louder up to its range.</summary>
        public bool StealthCue = true;

        /// <summary>A boss's blow far ahead and wide (Doryani's Triumph's self-destruct): the seconds left, the way away while in its reach, and a countdown beep from where the boss is.</summary>
        public bool BlastWarnings = true;

        /// <summary>How long before the blow the parry cue stops, milliseconds: raise it if you press late, lower it if you press early.</summary>
        public int ParryLeadMs = 150;

        /// <summary>A heartbeat that leads to the part of a boss worth striking: the Devourer's head, not its tail.</summary>
        public bool BossWeakPoint = true;

        /// <summary>Raise Shield: a rising clank as you raise your shield, a falling one as it comes down.</summary>
        public bool ShieldSounds = true;

        /// <summary>A hammer blow as the Perfect Timing window of the skill you hold opens (Perfect Strike, Snipe, Gathering Storm).</summary>
        public bool PerfectTimingCue = true;

        /// <summary>Say the heavy stun bar that blocking with a raised shield or parrying fills, at half, three quarters and nine tenths.</summary>
        public bool AnnounceStunBar = true;

        /// <summary>
        ///     Culling Strike (Killing Palm): a falling chime from an enemy now low enough to be culled. By default only while a
        ///     skill of the character's culls (<see cref="Services.CullThreshold.WithSkill"/>); always, for culling from gear;
        ///     or never. Replaces the switch "CullCues", off by default, that a Monk never found.
        /// </summary>
        public string CullCue = Services.CullThreshold.WithSkill;

        /// <summary>A small bell from what your skills placed and left standing (Tempest Bell, an ice crystal), to find it again.</summary>
        public bool DeployedCues = true;

        /// <summary>
        ///     A sound of its own for each enemy state skills pay off on — heavy stunned, frozen, electrocuted, pinned,
        ///     armour broken, dazed, parried — from the enemy's side as it begins; a rare or unique enemy is named too.
        /// </summary>
        public bool EnemyStateCues = true;

        /// <summary>
        ///     Primed for Stun: a rising wind-up from an enemy whose heavy stun buildup now lets a big hit stun it (Boneshatter's
        ///     shockwave). Apart from the other states because every build's hits build stun.
        /// </summary>
        public bool PrimedStunCues = true;

        /// <summary>
        ///     A sound of its own for each ailment an enemy is put in — bleeding, poisoned, ignited, chilled, shocked — from the
        ///     enemy's side as it begins, with no name said even for a rare or unique. Apart from the other states because hits
        ///     apply ailments all the time.
        /// </summary>
        public bool EnemyAilmentCues = true;

        /// <summary>
        ///     A sound as a skill of yours picks up a ground surface it is boosted by (Cyclone through Ignited, Chilled or
        ///     Shocked Ground, Blood or Sand): its own figure for each.
        /// </summary>
        public bool GroundEmpowerCues = true;

        /// <summary>Name the monster, NPC or object the right stick aims at.</summary>
        public bool AnnounceTarget = true;

        /// <summary>Read a magic or rare monster's modifiers after its name when it is aimed at (D2R enchantments).</summary>
        public bool AnnounceMonsterMods = true;

        /// <summary>The buffs an aimed monster's life bar shows (marks, Decay, ailments, curses), after its life.</summary>
        public bool AnnounceTargetBuffs = true;

        /// <summary>Name what you walk up to or stand on: checkpoints, NPCs, the stash, chests, items, exits.</summary>
        public bool AnnounceNearby = true;

        /// <summary>Name the places of the map you walk into and the props in reach: "bridge", "stairs", "cart", "well".</summary>
        public bool AnnouncePlaces = true;

        /// <summary>
        ///     Name the stairs, doors and bridges that come in sight, with their side; off: they are named when walked into
        ///     (the owner, 2026-11-16: the distance was too much speech, the sounds are what to learn).
        /// </summary>
        public bool AnnouncePlacesAhead;

        /// <summary>Say a fork of the map as you walk into it: which ways go on, which are dead ends, which are explored.</summary>
        public bool AnnounceForks = true;

        /// <summary>Brief: forks say only the ways still to explore and map parts no percent (the owner, 2026-12-01).</summary>
        public string PlaceLines = Services.PlaceDetail.Brief;

        /// <summary>On leaving a fork, say the ways there still going on: "One way left pending to the left".</summary>
        public bool PendingWaysOnLeaving = true;

        /// <summary>At a dead end or a place with nothing new, say the nearest way left pending at a fork, with its way.</summary>
        public bool PendingWaysAtDeadEnds = true;

        /// <summary>At an exit of the area, say how many ways are left pending and the nearest, with its way.</summary>
        public bool PendingWaysAtExits = true;

        /// <summary>Name the rooms the game's layouts name as you walk into them: "Chapel", "Wine cellar"; again when you come back.</summary>
        public bool AnnounceRooms = true;

        /// <summary>The radar's rays turn to the screen's diagonals where the map's ways run only along them (Ogham Manor).</summary>
        public bool RadarFollowsMap = true;

        /// <summary>The radar tells a wall sooner the faster you move toward it: the same half second running as walking.</summary>
        public bool RadarFollowsSpeed = true;

        /// <summary>A radar way already heard sounds again with the unexplored mark when it turns out to lead onto unexplored ground.</summary>
        public bool RadarRemark = true;

        /// <summary>Semitones the radar's cues above the player are raised by, and those below lowered by; 0 for the cues' own pitch.</summary>
        public int RadarUpSemitones = 0;
        public int RadarDownSemitones = 0;

        /// <summary>Say what A uses (the label the game marks with the button) whenever it changes: "Stash, A".</summary>
        public bool AnnounceInteractTarget = true;

        /// <summary>A short sound for each enemy on screen: side by stereo, below you by a lower pitch, nearer by a faster beat.</summary>
        public bool EnemySounds = true;

        /// <summary>What an enemy sounds like: "steps", footsteps that also grow louder as it nears, or "growl", the mod's first sound.</summary>
        public string EnemySoundSet = Services.EnemySoundSet.Steps;

        /// <summary>A light wooden tap for the nearest NPC on screen, faster as they get closer; a call for a player down.</summary>
        public bool NpcSounds = true;

        /// <summary>A double tap for the nearest other player on screen (with NPC sounds on); off quiets a crowded town.</summary>
        public bool PlayerSounds = true;

        /// <summary>A thud when you push the stick into a wall and stop.</summary>
        public bool WallBump = true;

        /// <summary>Say "Level 3" when the character levels up.</summary>
        public bool AnnounceLevelUp = true;

        /// <summary>Navigation radar: a cue when the way up, left, right or down on screen changes (tin exit, breath open floor, tock wall).</summary>
        public bool Radar = true;

        /// <summary>The radar's wall cue knocks hollow when the wall is a small obstacle the player can step round.</summary>
        public bool SmallObstacles = true;

        /// <summary>The radar's tin also marks a doorway ahead: the way leads to another space, it is not only floor.</summary>
        public bool RadarRooms = true;

        /// <summary>Local co-op: the mod reads for player 1 (alone, always player 1).</summary>
        public bool ReadPlayer1 = true;

        /// <summary>
        ///     Local co-op: the mod reads for player 2. Alone, it follows player 2 instead of player 1; with both on, player 2
        ///     gets a radar of its own, in its own sounds (plucked strings and a whistle).
        /// </summary>
        public bool ReadPlayer2 = false;

        /// <summary>Poe2Access.exe looks for a newer release when it starts and asks before installing it (it reads this file).</summary>
        public bool CheckForUpdates = true;

        /// <summary>Poe2Access.exe offers to download Path of Building when it starts and it is not found; "no" turns this off (it reads this file).</summary>
        public bool OfferPathOfBuilding = true;

        /// <summary>The folder Path of Building is in; empty looks in its usual places (PoBInstall.Find).</summary>
        public string PathOfBuildingFolder = string.Empty;

        /// <summary>Path of Building calculates against this kind of boss (PoBEnemy.Bosses).</summary>
        public string PoBEnemyBoss = Services.PoBEnemy.NoBoss;

        /// <summary>Path of Building calculates against a rare or unique enemy.</summary>
        public bool PoBEnemyRare = false;

        /// <summary>The enemy's level for Path of Building; 0 is the area's level.</summary>
        public int PoBEnemyLevel = 0;

        /// <summary>The skills left out of Path of Building's all skills' damage: "character name, a tab, skill gem id" each.</summary>
        public System.Collections.Generic.List<string> PoBSkillsLeftOut = new();

        /// <summary>The values set on Path of Building's own options: "character name, a tab, option, a tab, value" each.</summary>
        public System.Collections.Generic.List<string> PoBOptions = new();

        /// <summary>The part of each skill Path of Building calculates: "character name, a tab, skill gem id, a tab, part from 1" each.</summary>
        public System.Collections.Generic.List<string> PoBSkillParts = new();

        /// <summary>The flasks and charms Path of Building counts in use: "character name, a tab, slot ("Flask 1"), a tab, true" each.</summary>
        public System.Collections.Generic.List<string> PoBFlasksInUse = new();

        /// <summary>The mod tutorial (docs/tutorial.md): its start question and lessons for new characters; off is the start question's "never ask again".</summary>
        public bool Tutorial = true;

        // Speech priority (D2R): per kind of news, "waits" (its turn), "urgent" (cuts in when urgent), "cuts" (cuts in),
        // or "holds" (cuts in and later news queues behind it for a moment).

        /// <summary>A harmful state begins: delivery level.</summary>
        public string SpeechStatusBegins = "holds";

        /// <summary>A harmful state ends: delivery level.</summary>
        public string SpeechStatusEnds = "cuts";

        /// <summary>Low life and mana: delivery level.</summary>
        public string SpeechLifeAndMana = "urgent";

        /// <summary>Boss life: delivery level.</summary>
        public string SpeechBossLife = "urgent";

        /// <summary>Names of what the aim lands on: delivery level.</summary>
        public string SpeechEnemyNames = "urgent";

        /// <summary>New objectives and tutorial lines: delivery level.</summary>
        public string SpeechQuest = "waits";

        /// <summary>Areas, discoveries and things nearby: delivery level.</summary>
        public string SpeechPlaces = "urgent";

        /// <summary>Picked-up items: delivery level.</summary>
        public string SpeechGroundItems = "waits";

        /// <summary>Arriving with the guide: delivery level.</summary>
        public string SpeechArrivals = "holds";

        /// <summary>Charges, infusions, surges and Rage: delivery level.</summary>
        public string SpeechCharges = "waits";

        /// <summary>Combo points: delivery level.</summary>
        public string SpeechCombo = "waits";

        /// <summary>Skills usable again after their cooldown: delivery level.</summary>
        public string SpeechCooldowns = "waits";

        /// <summary>Say what the cursor takes in hand in the inventory and when it lets go (D2R item in hand).</summary>
        public bool AnnounceHand = true;

        /// <summary>Say what is equipped or unequipped, and what arrives in or leaves the inventory in a panel (D2R arrivals).</summary>
        public bool AnnounceMoves = true;

        /// <summary>Reach ping (D2R): two rising notes when an enemy in sight comes within melee reach.</summary>
        public bool MeleeReach = true;

        /// <summary>Gap between your body and the enemy's at which the reach ping fires, world units (~400 per second of walking).</summary>
        public int MeleeReachRange = 40;

        /// <summary>Wall tones (D2R): a soft noise band per screen direction that swells as a wall closes in. Off by default.</summary>
        public bool WallTones = false;

        /// <summary>After a while walking without new ground, a sound plays for a few seconds on the side the way on lies.</summary>
        public bool LostHint = true;

        /// <summary>How long the player walks without new ground before that sound plays.</summary>
        public int LostHintSeconds = 180;

        /// <summary>
        ///     The same sound after this many seconds walking over ground already seen, toward the nearest unexplored ground that
        ///     goes on: exploring by walking, with no list to pick from (user 2026-11-12). 0 for never; a first guess.
        /// </summary>
        public int UnexploredHintSeconds = 30;

        /// <summary>
        ///     The same sound once the player has moved this many minutes through an area, new ground or not (a dead end is new
        ///     ground): 0 for never. A first guess, to tune by ear (2026-11-12).
        /// </summary>
        public int LostHintAreaMinutes = 10;

        /// <summary>...and after this many, the way on in words, with its route: 0 for never.</summary>
        public int LostSpokenHintMinutes = 20;

        /// <summary>The cues GGG placed on the maps are said once on walking past them.</summary>
        public bool MapHints = true;

        /// <summary>A map hint says which way it goes, by the walk to where it leads.</summary>
        public bool MapHintSides = true;

        /// <summary>A map hint that runs somewhere (a river, a road) sounds toward the way while the player follows it.</summary>
        public bool TrailCue = true;

        /// <summary>D2R unexplored mark: a radar open-way or exit cue toward unseen ground ends in two pips.</summary>
        public bool UnexploredMark = true;

        /// <summary>The area's announcement says which part of the map the player starts in.</summary>
        public bool AreaCorner = true;

        /// <summary>...and whether the map is the same in every instance.</summary>
        public bool AreaLayout = true;

        /// <summary>Walking into another part of the map says it, with how much of it is explored.</summary>
        public bool AnnounceMapParts = true;

        /// <summary>How far ahead a wall starts to sound for the wall tones, in world units (~400 per second of walking).</summary>
        public int WallToneRange = 600;

        /// <summary>The game's own sounds for the nearest item, chest or shrine, exit or portal, and waypoint or checkpoint on screen.</summary>
        public bool ObjectSounds = true;

        /// <summary>While the guide beacon leads, name each turn as you reach it: "Ahora arriba a la derecha, 12".</summary>
        public bool RoutePrompts = true;

        /// <summary>In the passive tree the D-pad finds keystones, notables and jewel sockets, and locked nodes say what they cost.</summary>
        public bool PassiveFinder = true;

        /// <summary>While the tree's finder or the Build Planner leads, a node on the way is its name and the way on (user 2026-11-10: "es muy verboso").</summary>
        public bool PassiveGuideBrief = true;

        /// <summary>On the Atlas map, the node landed on says its name, whether it is locked, accessible or completed, what it holds and its links.</summary>
        public bool AnnounceAtlasNodes = true;

        /// <summary>On the Atlas map, L1/R1 walk destinations and, with L2 held, their lists; each landing says the next push toward one chosen.</summary>
        public bool AtlasFinder = true;

        /// <summary>The Trial's honour is said as it falls past every tenth.</summary>
        public bool AnnounceHonour = true;

        /// <summary>The Trial's sacred water and keys are said as they are gained.</summary>
        public bool AnnounceTrialCounters = true;

        /// <summary>The dodge warning from where a Trial's trap is about to strike.</summary>
        public bool TrialTrapCues = true;

        /// <summary>The Trial of Chaos' round and the Death Crystals left are said as they change; the room door the Trial opens is said with the way to it.</summary>
        public bool AnnounceTrialProgress = true;

        /// <summary>The area's modifiers on arrival (the HUD's Map Modifiers panel) and the revives a map leaves.</summary>
        public bool AnnounceAreaModifiers = true;

        /// <summary>The league mechanics' progress, a shrine's effect, the Delirium fog and what an Expedition charge would blow are said.</summary>
        public bool AnnounceLeagues = true;

        /// <summary>A clock falling on the HUD is said as it passes 60, 30, 20, 10 and 5 seconds.</summary>
        public bool AnnounceTimers = true;

        /// <summary>The guide goes by itself from one Death Crystal to the next while the room asks for them.</summary>
        public bool GuideTimed = true;

        /// <summary>The guide beacon starts on whatever the scanner names, with no press to confirm it (D2R).</summary>
        public bool AutoGuide;

        /// <summary>The guide to unexplored ground goes on by itself to the next as it is seen, until the area's ground is explored.</summary>
        public bool GuideExplores = true;

        /// <summary>Unexplored ground and the ways of a fork say which known place (an exit, a boss room, the quest's) they lead to.</summary>
        public bool NameKnownWays = true;

        /// <summary>Name the first sighting of an exit, waypoint, checkpoint or boss in an area, and a barrier that opens.</summary>
        public bool AnnounceDiscoveries = true;

        /// <summary>
        ///     On the world map, say the places its exclamation marks are on ("Quest location"), the nearest active waypoint to each when
        ///     the map opens, and where a quest of its list (Square) is marked.
        /// </summary>
        public bool AnnounceQuestMarks = true;

        /// <summary>
        ///     On the world map, end an area's pin with the areas it connects to that the map draws: "Connected to: Ziggurat
        ///     Encampment, Infested Barrens, The Matlan Waterways and The Venom Crypts".
        /// </summary>
        public bool AnnounceMapConnections = true;

        /// <summary>Name the enemies coming into view, a pack in one line: "Ahogado, 3, derecha".</summary>
        public bool AnnounceEnemies = true;

        /// <summary>Each pack's direction after its name; off, the names only: "Ahogado, 3".</summary>
        public bool EnemyDirections = true;

        /// <summary>Say what arrives in the inventory while playing: "Recogido: Traje de ermitaño".</summary>
        public bool AnnouncePickups = true;

        /// <summary>Two short blips when the game's target lands on a living enemy (D2R crosshair).</summary>
        public bool CrosshairBeep = true;

        /// <summary>Life warnings at or under this percent cut in when urgent (the game plays its own low-life heartbeat).</summary>
        public int LowLifeBelow = 25;

        /// <summary>Say when a harmful state begins and ends: frozen, chilled, shocked, ignited, poisoned, bleeding, stunned, slowed, cursed.</summary>
        public bool StatusAlerts = true;

        /// <summary>
        ///     Charges, the Sorceress's Infusions, the Surges, Druidic Prowess and Arcane Surge: the count said once it settles;
        ///     Rage when it fills and when it runs out. Replaces "ChargeAlerts", which also held the ticks and the Combo.
        /// </summary>
        public bool ChargeSpeech = true;

        /// <summary>The same as <see cref="ChargeSpeech"/>, heard: a tick per one held as one is gained, a lower one as one goes.</summary>
        public bool ChargeSounds = true;

        /// <summary>Tempest Bell's Combo: its count said once it settles.</summary>
        public bool ComboSpeech = true;

        /// <summary>Tempest Bell's Combo heard: a tick per point held as one is gained, a lower one as it drains.</summary>
        public bool ComboSounds = true;

        /// <summary>Name a skill when its cooldown runs out and it can be used again: "Granada explosiva disponible".</summary>
        public bool CooldownSpeech = true;

        /// <summary>
        ///     The shortest cooldown, in seconds, worth announcing as ready (speech and sound); 0 for every skill. A grenade
        ///     on 3.4 s said "disponible" 27 times in one fight; the default is a first guess.
        /// </summary>
        public int CooldownMinSeconds = 6;

        /// <summary>The same as <see cref="CooldownSpeech"/>, heard: a bolt's click as a skill can be used again.</summary>
        public bool CooldownSounds = true;

        /// <summary>Volume of all the mod's sounds, percent (0-300; above 100 a cue is driven louder, see AudioCueService).</summary>
        public int SoundVolume = 100;

        /// <summary>Radar and enemy sound volumes, percent of their designed level (0-300), under SoundVolume.</summary>
        public int RadarVolume = 100;
        public int EnemyVolume = 100;

        /// <summary>Dodge warning and parry cue volume, percent (0-300), apart from the enemy sounds so the warnings can stand out.</summary>
        public int DodgeVolume = 100;

        /// <summary>Guide beacon volume (hold L3, press the right stick on a scanner choice), percent (0-300).</summary>
        public int BeaconVolume = 100;

        /// <summary>
        ///     Which items on the ground sound and are named on approach (D2R loot filter): "all", "magic" (magic or
        ///     better) or "valuable" (currency, gold, gems, quest items, rares and uniques). The scanner lists them all.
        /// </summary>
        public string LootSounds = Services.LootFilter.All;

        /// <summary>The sounds of loot (items, chests, bodies, shrines): "poe2", the game's own, or "diablo4" (D2R item sound sets).</summary>
        public string ItemSounds = Services.ItemSoundSet.Game;

        /// <summary>
        ///     When loot (items on the ground, chests, bodies, breakables, league altars) stops sounding and being named: in a fight with a rare or unique monster ("rares"),
        ///     with any enemy ("any"), or "never" (<see cref="Services.FightState"/>).
        /// </summary>
        public string QuietItemsInFights = Services.FightState.RaresAndUniques;

        /// <summary>
        ///     When characters' chat lines (NPC shouts, a boss's taunts, local chat) are skipped: in a fight with a rare or
        ///     unique monster ("rares"), with any enemy ("any"), or "never". Whispers, party and the player's own lines stay.
        /// </summary>
        public string QuietChatInFights = Services.FightState.RaresAndUniques;

        /// <summary>Volume of the object sounds (game sounds for loot, chests, exits, waypoints), percent (0-300).</summary>
        public int ObjectVolume = 70;

        /// <summary>Each sound's own volume by its sound glossary key, percent (0-300) of its group's volume; one not listed is at 100.</summary>
        public System.Collections.Generic.Dictionary<string, int> SoundLevels = new();

        /// <summary>
        ///     Research: dump the UI tree automatically once per screen (game state) after it settles, and log every focused
        ///     widget's surroundings. Off unless the settings file turns it on (the development install's does): a player whose
        ///     file was lost or does not parse must not get a dump per screen on the frame thread and a log that only grows.
        /// </summary>
        public bool ResearchMode;

        /// <summary>Only dump UI subtrees whose visibility flag is set (their ancestors' too, implicitly).</summary>
        public bool UiDumpVisibleOnly = false;

        /// <summary>Hex address of a UI element to dump from instead of auto-discovered roots (research aid; empty = auto).</summary>
        public string UiDumpRootAddressOverride = string.Empty;

        /// <summary>Safety caps for the research dumper so a corrupt pointer can never hang the overlay.</summary>
        public int UiDumpMaxDepth = 40;
        public int UiDumpMaxNodes = 20000;
    }
}
