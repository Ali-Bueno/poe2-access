namespace Poe2Accessibility
{
    using System;

    /// <summary>Spoken strings of the mod's settings menu: setting and group names, the sound glossary, the controls help and choice values.</summary>
    public static partial class Announcements
    {
        /// <summary>Spoken name of a setting of the settings menu, by field name.</summary>
        public static string SettingName(string field) => field switch
        {
            nameof(AccessibilitySettings.AnnounceTarget) => T("Target names", "Nombres de objetivos"),
            nameof(AccessibilitySettings.AnnounceMonsterMods) => T("Monster modifiers", "Modificadores de monstruos"),
            nameof(AccessibilitySettings.AnnounceTargetBuffs) => T("Marks, curses and ailments on the aimed monster", "Marcas, maldiciones y estados del monstruo apuntado"),
            nameof(AccessibilitySettings.AnnounceLowLife) => T("Low life warnings", "Avisos de vida baja"),
            nameof(AccessibilitySettings.AnnounceLowMana) => T("Low mana warnings", "Avisos de maná bajo"),
            nameof(AccessibilitySettings.AnnounceEnergyShield) => T("Energy shield warnings", "Avisos de escudo de energía"),
            nameof(AccessibilitySettings.AnnounceFlasks) => T("Flask uses", "Usos de los frascos"),
            nameof(AccessibilitySettings.AnnounceBossLife) => T("Boss life", "Vida de jefes"),
            nameof(AccessibilitySettings.StatusAlerts) => T("Harmful states", "Estados alterados"),
            nameof(AccessibilitySettings.ChargeSpeech) => T("Say charges, infusions, surges and Rage", "Decir cargas, infusiones, sobrecargas y furia"),
            nameof(AccessibilitySettings.ChargeSounds) => T("Sounds of charges, infusions, surges and Rage", "Sonidos de cargas, infusiones, sobrecargas y furia"),
            nameof(AccessibilitySettings.ComboSpeech) => T("Say combo points", "Decir puntos de combo"),
            nameof(AccessibilitySettings.ComboSounds) => T("Sounds of combo points", "Sonidos de puntos de combo"),
            nameof(AccessibilitySettings.CooldownSpeech) => T("Say skills ready after their cooldown", "Decir habilidades listas tras recargarse"),
            nameof(AccessibilitySettings.CooldownMinSeconds) => T("Skills ready: shortest cooldown worth announcing, seconds, 0 for every skill", "Habilidades listas: recarga más corta que se anuncia, segundos, 0 para todas"),
            nameof(AccessibilitySettings.CooldownSounds) => T("Sound of skills ready after their cooldown", "Sonido de habilidades listas tras recargarse"),
            nameof(AccessibilitySettings.AnnounceNearby) => T("Name nearby things", "Nombrar cosas cercanas"),
            nameof(AccessibilitySettings.AnnouncePlaces) => T("Name places you walk into", "Nombrar los lugares por los que pasas"),
            nameof(AccessibilitySettings.AnnounceForks) => T("Say the forks you walk into and where their ways lead", "Decir los cruces por los que pasas y adónde llevan sus caminos"),
            nameof(AccessibilitySettings.PlaceLines) => T("How much forks and parts of the map say", "Cuánto dicen los cruces y las partes del mapa"),
            nameof(AccessibilitySettings.PendingWaysOnLeaving) => T("On leaving a fork, say the ways there still to explore", "Al dejar un cruce, decir los caminos que quedan pendientes"),
            nameof(AccessibilitySettings.PendingWaysAtDeadEnds) => T("At a dead end, say the nearest way left pending", "En un callejón sin salida, decir el camino pendiente más cercano"),
            nameof(AccessibilitySettings.PendingWaysAtExits) => T("At an exit of the area, say the ways left pending", "En una salida del área, decir los caminos pendientes"),
            nameof(AccessibilitySettings.AnnounceRooms) => T("Name the rooms you walk into: chapel, wine cellar", "Nombrar las salas en las que entras: capilla, bodega"),
            nameof(AccessibilitySettings.AnnouncePlacesAhead) => T("Name the stairs, doors and passages you see coming", "Nombrar las escaleras, puertas y pasos que se ven venir"),
            nameof(AccessibilitySettings.AnnounceInteractTarget) => T("What the interact button uses", "Lo que usa el botón de interactuar"),
            nameof(AccessibilitySettings.AnnounceChat) => T("Chat", "Chat"),
            nameof(AccessibilitySettings.AnnounceCinematics) => T("Cinematics: the skip prompt and the narrator's lines", "Cinemáticas: el aviso para saltarlas y las frases del narrador"),
            nameof(AccessibilitySettings.ReadDialogueLines) => T("NPC dialogue lines (voiced in English)", "Frases de los diálogos con personajes (con voz en inglés)"),
            nameof(AccessibilitySettings.AnnouncePlayerChat) => T("Global and trade chat", "Chat global y de comercio"),
            nameof(AccessibilitySettings.ReadTooltipsOnFocus) => T("Whole tooltips on focus", "Descripciones completas al enfocar"),
            nameof(AccessibilitySettings.GroundItemTooltipOnHold) => T("Hold L3 next to an item: its tooltip", "Mantener L3 junto a un objeto: su descripción"),
            nameof(AccessibilitySettings.RepeatOnBlockedMove) => T("Say the control again when a direction moves nothing", "Repetir el control cuando una dirección no mueve nada"),
            nameof(AccessibilitySettings.SearchMatchSound) => T("Sound on items a search highlights", "Sonido en los objetos que resalta una búsqueda"),
            nameof(AccessibilitySettings.InspectCompareTable) => T("Read Inspect Mode with the right stick", "Leer el modo inspección con el stick derecho"),
            nameof(AccessibilitySettings.AnnouncePickups) => T("Picked up items", "Objetos recogidos"),
            nameof(AccessibilitySettings.AnnounceDiscoveries) => T("Discoveries", "Descubrimientos"),
            nameof(AccessibilitySettings.AnnounceQuestMarks) => T("Quest locations on the world map and the nearest waypoint", "Lugares de misión en el mapa del mundo y el transportador más cercano"),
            nameof(AccessibilitySettings.AnnounceMapConnections) => T("Connected areas on the world map", "Zonas conectadas en el mapa del mundo"),
            nameof(AccessibilitySettings.AnnounceEnemies) => T("Enemies coming into view", "Enemigos que aparecen"),
            nameof(AccessibilitySettings.EnemyDirections) => T("Direction of enemies coming into view", "Dirección de los enemigos que aparecen"),
            nameof(AccessibilitySettings.QuietItemsInFights) => T("Silence loot, chests and altars in fights", "Silenciar objetos, cofres y altares en combate"),
            nameof(AccessibilitySettings.QuietChatInFights) => T("Silence characters' lines in fights", "Silenciar frases de personajes en combate"),
            nameof(AccessibilitySettings.AnnounceHand) => T("Item in hand", "Objeto en la mano"),
            nameof(AccessibilitySettings.AnnounceMoves) => T("Equipped and moved items", "Objetos equipados y movidos"),
            nameof(AccessibilitySettings.RoutePrompts) => T("Turn prompts", "Indicaciones de giro"),
            nameof(AccessibilitySettings.PassiveFinder) => T("Passive tree finder on the D-pad", "Buscador del árbol de pasivas en la cruceta"),
            nameof(AccessibilitySettings.PassiveGuideBrief) => T("Brief passive tree guide", "Guía breve en el árbol de pasivas"),
            nameof(AccessibilitySettings.AnnounceAtlasNodes) => T("Atlas node landed on, with its state", "Nodo del Atlas al llegar, con su estado"),
            nameof(AccessibilitySettings.AtlasFinder) => T("Atlas destination finder on the shoulder buttons", "Buscador de destinos del Atlas en los botones superiores"),
            nameof(AccessibilitySettings.AutoGuide) => T("Guide to the scanner's choice without confirming", "Guiar a lo elegido en el escáner sin confirmar"),
            nameof(AccessibilitySettings.GuideExplores) => T("Guide to unexplored ground goes on to the next", "La guía a una zona sin explorar sigue a la siguiente"),
            nameof(AccessibilitySettings.NameKnownWays) => T("Say which known place a fork's way or unexplored ground leads to", "Decir a qué lugar conocido lleva un camino de un cruce o una zona sin explorar"),
            nameof(AccessibilitySettings.TriggerModButtonInHideout) => T("Secondary skill set button as the mod button in hideouts", "Botón del set de habilidades secundario como botón del mod en los escondites"),
            nameof(AccessibilitySettings.AnnounceHideoutEditor) => T("Hideout Editor opening, closing and carrying", "Editor de la guarida: abrirlo, cerrarlo y llevar cosas"),
            nameof(AccessibilitySettings.AnnounceTimers) => T("Countdown timers", "Cuentas atrás"),
            nameof(AccessibilitySettings.AnnounceHonour) => T("Honour in the Trial", "Honor en la Prueba"),
            nameof(AccessibilitySettings.AnnounceTrialCounters) => T("Sacred water and keys in the Trial", "Agua sagrada y llaves en la Prueba"),
            nameof(AccessibilitySettings.TrialTrapCues) => T("Trial traps about to strike", "Trampas de la Prueba a punto de saltar"),
            nameof(AccessibilitySettings.GuideTimed) => T(
                "Guide by itself to each Death Crystal and, with a soul core in hand, to a Stone Altar",
                "Guiar solo a cada cristal de la muerte y, con un núcleo de alma en la mano, a un altar de piedra"),
            nameof(AccessibilitySettings.AnnounceTrialProgress) => T("Trial rounds, crystals left, room doors and Ruin", "Rondas, cristales restantes, puertas de la Prueba y Ruina"),
            nameof(AccessibilitySettings.AnnounceAreaModifiers) => T("The area's modifiers on arrival and a map's revives left", "Modificadores del área al llegar y resurrecciones que quedan en un mapa"),
            nameof(AccessibilitySettings.AnnounceLeagues) => T(
                "League mechanics: progress, shrines, the Delirium fog and Expedition charges",
                "Mecánicas de liga: progreso, santuarios, niebla del delirio y explosivos de expedición"),
            nameof(AccessibilitySettings.AnnounceLevelUp) => T("Level up", "Subida de nivel"),
            nameof(AccessibilitySettings.Radar) => T("Radar", "Radar"),
            nameof(AccessibilitySettings.ReadPlayer1) => T("Local co-op: read for player 1", "Cooperativo local: lectura para el jugador 1"),
            nameof(AccessibilitySettings.ReadPlayer2) => T("Local co-op: read for player 2", "Cooperativo local: lectura para el jugador 2"),
            nameof(AccessibilitySettings.KeyboardPad) => T("Use keyboard as controller", "Usar el teclado como mando"),
            nameof(AccessibilitySettings.CheckForUpdates) => T("Check for updates at start", "Buscar actualizaciones al iniciar"),
            nameof(AccessibilitySettings.OfferPathOfBuilding) => T("Offer to download Path of Building at start", "Ofrecer descargar Path of Building al iniciar"),
            nameof(AccessibilitySettings.PoBEnemyBoss) => T("Enemy is a boss", "El enemigo es un jefe"),
            nameof(AccessibilitySettings.PoBEnemyRare) => T("Enemy is rare or unique", "El enemigo es raro o único"),
            nameof(AccessibilitySettings.PoBEnemyLevel) => T("Enemy level", "Nivel del enemigo"),
            nameof(AccessibilitySettings.Tutorial) => T("Mod tutorial for new characters", "Tutorial del mod para personajes nuevos"),
            nameof(AccessibilitySettings.SmallObstacles) => T("Small obstacles sound hollow", "Obstáculos pequeños con toc hueco"),
            nameof(AccessibilitySettings.RadarRooms) => T("Radar: tin at the way into another room", "Radar: ding al pasar a otra sala"),
            nameof(AccessibilitySettings.WallTones) => T("Wall tones", "Tonos de pared"),
            nameof(AccessibilitySettings.LostHint) => T("Sound hint when lost", "Pista sonora si te pierdes"),
            nameof(AccessibilitySettings.LostHintSeconds) => T("Sound hint: seconds walking without new ground", "Pista sonora: segundos andando sin terreno nuevo"),
            nameof(AccessibilitySettings.UnexploredHintSeconds) => T("Sound toward unexplored ground: seconds walking over ground already seen, 0 for never", "Sonido hacia terreno sin explorar: segundos andando por terreno ya visto, 0 para nunca"),
            nameof(AccessibilitySettings.LostHintAreaMinutes) => T("Sound hint: minutes moving through an area, 0 for never", "Pista sonora: minutos andando por una zona, 0 para nunca"),
            nameof(AccessibilitySettings.LostSpokenHintMinutes) => T("Spoken hint of the way on: minutes moving through an area, 0 for never", "Pista hablada del camino: minutos andando por una zona, 0 para nunca"),
            nameof(AccessibilitySettings.MapHints) => T("Map hints when passing them", "Pistas del mapa al pasar"),
            nameof(AccessibilitySettings.MapHintSides) => T("Map hints: say which way they go", "Pistas del mapa: decir hacia qué lado van"),
            nameof(AccessibilitySettings.RadarFollowsMap) => T("Radar: turn diagonal where the corridors run diagonal", "Radar: girar en diagonal donde los pasillos van en diagonal"),
            nameof(AccessibilitySettings.RadarFollowsSpeed) => T("Radar: tell walls sooner when moving faster", "Radar: avisar antes de las paredes al ir más rápido"),
            nameof(AccessibilitySettings.RadarRemark) => T("Radar: sound a way again when it turns out to lead to unexplored ground", "Radar: repetir un camino cuando resulta que lleva a terreno sin explorar"),
            nameof(AccessibilitySettings.RadarUpSemitones) => T("Radar: raise the sounds above you, in semitones", "Radar: semitonos más agudo hacia arriba"),
            nameof(AccessibilitySettings.RadarDownSemitones) => T("Radar: lower the sounds below you, in semitones", "Radar: semitonos más grave hacia abajo"),
            nameof(AccessibilitySettings.UnexploredMark) => T("Radar: unexplored mark", "Radar: marca de sin explorar"),
            nameof(AccessibilitySettings.AreaCorner) => T("Say the map corner on entering an area", "Decir la esquina del mapa al entrar en un área"),
            nameof(AccessibilitySettings.AnnounceMapParts) => T("Say the part of the map you walk into and the parts finished", "Decir la parte del mapa en la que entras y las que completas"),
            nameof(AccessibilitySettings.TrailCue) => T("Map hints: sound while following a trail", "Pistas del mapa: sonido al seguir un rastro"),
            nameof(AccessibilitySettings.AreaLayout) => T("Say whether the map changes on entering an area", "Decir si el mapa cambia al entrar en un área"),
            nameof(AccessibilitySettings.SpeechStatusBegins) => T("Speech: a state begins", "Voz: empieza un estado"),
            nameof(AccessibilitySettings.SpeechStatusEnds) => T("Speech: a state ends", "Voz: termina un estado"),
            nameof(AccessibilitySettings.SpeechLifeAndMana) => T("Speech: low life and mana", "Voz: vida y maná bajos"),
            nameof(AccessibilitySettings.SpeechBossLife) => T("Speech: boss life", "Voz: vida del jefe"),
            nameof(AccessibilitySettings.SpeechEnemyNames) => T("Speech: enemy names", "Voz: nombres de enemigos"),
            nameof(AccessibilitySettings.SpeechQuest) => T("Speech: objectives", "Voz: objetivos"),
            nameof(AccessibilitySettings.SpeechPlaces) => T("Speech: places and things nearby", "Voz: lugares y cosas cercanas"),
            nameof(AccessibilitySettings.SpeechGroundItems) => T("Speech: picked-up items", "Voz: objetos recogidos"),
            nameof(AccessibilitySettings.SpeechArrivals) => T("Speech: arrivals", "Voz: llegadas"),
            nameof(AccessibilitySettings.SpeechCharges) => T("Speech: charges", "Voz: cargas"),
            nameof(AccessibilitySettings.SpeechCombo) => T("Speech: combo points", "Voz: puntos de combo"),
            nameof(AccessibilitySettings.SpeechCooldowns) => T("Speech: skills ready", "Voz: habilidades listas"),
            nameof(AccessibilitySettings.WallToneRange) => T("Wall tone range", "Alcance de los tonos de pared"),
            nameof(AccessibilitySettings.MeleeReach) => T("Reach ping", "Aviso de alcance cuerpo a cuerpo"),
            nameof(AccessibilitySettings.MeleeReachRange) => T("Reach distance", "Distancia de alcance"),
            nameof(AccessibilitySettings.EnemySounds) => T("Enemy sounds", "Sonidos de enemigos"),
            nameof(AccessibilitySettings.EnemySoundSet) => T("Enemy sound style", "Estilo de los sonidos de enemigos"),
            nameof(AccessibilitySettings.NpcSounds) => T("NPC sounds", "Sonidos de personajes"),
            nameof(AccessibilitySettings.PlayerSounds) => T("Other players' sounds", "Sonidos de otros jugadores"),
            nameof(AccessibilitySettings.WallBump) => T("Wall bump", "Choque con paredes"),
            nameof(AccessibilitySettings.ObjectSounds) => T("Object sounds", "Sonidos de objetos"),
            nameof(AccessibilitySettings.LootSounds) => T("Items heard and named", "Objetos que suenan y se nombran"),
            nameof(AccessibilitySettings.ItemSounds) => T("Item sound set", "Set de sonidos de objetos"),
            nameof(AccessibilitySettings.DodgeWarnings) => T("Dodge warnings", "Avisos para esquivar"),
            nameof(AccessibilitySettings.DodgeWarningsAllMonsters) => T("Dodge warnings for every monster", "Avisos para esquivar de todos los monstruos"),
            nameof(AccessibilitySettings.DodgeWarningsAllMonstersInTrials) => T("Dodge warnings for every monster in a trial", "Avisos para esquivar de todos los monstruos en las pruebas"),
            nameof(AccessibilitySettings.ParryCues) => T("Parry cue", "Aviso de Parada"),
            nameof(AccessibilitySettings.UnblockableCues) => T("Unblockable attack cue", "Aviso de ataque imbloqueable"),
            nameof(AccessibilitySettings.UnblockableNames) => T("Unblockable attack names", "Nombre de los ataques imbloqueables"),
            nameof(AccessibilitySettings.HazardAlarm) => T("Harmful ground alarm", "Alarma de suelo peligroso"),
            nameof(AccessibilitySettings.HazardWayOut) => T("Way out of harmful ground", "Salida del suelo peligroso"),
            nameof(AccessibilitySettings.TrapAheadTicks) => T("Traps ahead", "Trampas delante"),
            nameof(AccessibilitySettings.FloodWarnings) => T("Boss arena flood warnings", "Avisos de la lava o las olas que inundan la arena"),
            nameof(AccessibilitySettings.BlastWarnings) => T("Boss self-destruct warnings", "Avisos de autodestrucción del jefe"),
            nameof(AccessibilitySettings.StealthCue) => T("Enemies about to detect you in Stealth", "Enemigos a punto de detectarte en sigilo"),
            nameof(AccessibilitySettings.ParryLeadMs) => T("Parry cue lead, milliseconds", "Antelación del aviso de Parada, milisegundos"),
            nameof(AccessibilitySettings.BossWeakPoint) => T("Boss weak point heartbeat", "Latido del punto débil del jefe"),
            nameof(AccessibilitySettings.ShieldSounds) => T("Shield raised and lowered", "Escudo levantado y bajado"),
            nameof(AccessibilitySettings.AnnounceStunBar) => T("Stun bar while blocking", "Barra de aturdimiento al bloquear"),
            nameof(AccessibilitySettings.PerfectTimingCue) => T("Perfect Timing cue", "Aviso del momento perfecto"),
            nameof(AccessibilitySettings.CullCue) => T("Culling Strike cue", "Aviso de golpe de gracia"),
            nameof(AccessibilitySettings.DeployedCues) => T("Sound of what your skills place", "Sonido de lo que colocan tus habilidades"),
            nameof(AccessibilitySettings.EnemyStateCues) => T("Enemy state sounds", "Sonidos de estados del enemigo"),
            nameof(AccessibilitySettings.PrimedStunCues) => T("Primed for Stun sound", "Sonido de listo para el aturdimiento"),
            nameof(AccessibilitySettings.EnemyAilmentCues) => T("Enemy ailment sounds", "Sonidos de estados alterados del enemigo"),
            nameof(AccessibilitySettings.GroundEmpowerCues) => T("Ground pickup sound", "Sonido de suelo absorbido"),
            nameof(AccessibilitySettings.CrosshairBeep) => T("Crosshair beep", "Pitido de mira"),
            nameof(AccessibilitySettings.LowLifeBelow) => T("Urgent life warnings below", "Avisos de vida urgentes por debajo de"),
            nameof(AccessibilitySettings.SoundVolume) => T("Master volume", "Volumen general"),
            nameof(AccessibilitySettings.RadarVolume) => T("Radar volume", "Volumen del radar"),
            nameof(AccessibilitySettings.EnemyVolume) => T("Enemy volume", "Volumen de enemigos"),
            nameof(AccessibilitySettings.DodgeVolume) => T("Dodge and parry volume", "Volumen de esquiva y Parada"),
            nameof(AccessibilitySettings.BeaconVolume) => T("Guide volume", "Volumen de la guía"),
            nameof(AccessibilitySettings.ObjectVolume) => T("Object volume", "Volumen de objetos"),
            nameof(AccessibilitySettings.Language) => T("Language", "Idioma"),
            _ => field,
        };

        /// <summary>A sound's own volume listed beside its switch, among settings that are not volumes.</summary>
        public static string SoundVolumeName(string key)
        {
            var name = SoundName(key);
            return T($"{name} volume", $"Volumen: {name}");
        }

        /// <summary>Sound glossary: the name of each of the mod's sounds.</summary>
        public static string SoundName(string key) => key switch
        {
            "beacon" => T("Guide ping", "Ping de la guía"),
            Services.TutorialLessons.MessageSound => T("Tutorial message", "Mensaje del tutorial"),
            Services.TutorialLessons.StepDoneSound => T("Tutorial step done", "Paso del tutorial hecho"),
            "dodge" => T("Dodge warning", "Aviso para esquivar"),
            "parry" => T("Parry cue", "Aviso de Parada"),
            "unblockable" => T("Unblockable attack", "Ataque imbloqueable"),
            Services.CueSynth.GameUnblockableSound => T("The game's unblockable warning", "Aviso de imbloqueable del juego"),
            "hazard" => T("Harmful ground", "Suelo peligroso"),
            Services.HazardZoneWatch.TickSound => T("Trap ahead", "Trampa delante"),
            "crosshair" => T("Crosshair", "Mira"),
            "weak_point" => T("Boss weak point", "Punto débil del jefe"),
            Services.BossRefugeSounds.Lead => T("Boss fight shelter", "Refugio en un combate de jefe"),
            Services.BossThrowCue.Sound => T("Where to make a boss throw", "A dónde hacer que el jefe lance"),
            Services.StealthCue.Sound => T("Close to being detected in Stealth", "Cerca de que te detecten en sigilo"),
            Services.FloodCue.Sound => T("Lava flooding the arena", "Lava u ola que inunda la arena"),
            Services.CueSynth.BlastSound => T("Boss self-destruct countdown", "Cuenta atrás de la autodestrucción del jefe"),
            Services.BossRefugeSounds.Over => T("Shelter no longer needed", "Ya no hace falta el refugio"),
            Services.TrapWatch.StatueOpenSound => T("Statue opening its eyes", "Estatua que abre los ojos"),
            Services.CueSynth.GazeSound => T("A statue looking at you", "Una estatua te mira"),
            "shield_up" => T("Shield raised", "Escudo levantado"),
            Services.PerfectTimingWatch.SoundKey => T("Perfect Timing", "Momento perfecto"),
            "cull" => T("Culling Strike", "Golpe de gracia"),
            "charge_gained" => T("Charge gained", "Carga ganada"),
            "charge_lost" => T("Charge lost", "Carga perdida"),
            "power_charge" => T("Power charge", "Carga de poder"),
            "combo" => T("Combo point", "Punto de combo"),
            "skill_ready" => T("Skill ready", "Habilidad lista"),
            "deployed" => T("Placed by a skill", "Colocado por una habilidad"),
            "tempest_bell" => T("Tempest Bell", "Campana de tempestad"),
            "ice_crystal" => T("Ice crystal", "Cristal de hielo"),
            _ when StateOfSound(key) is { } state => EnemyStateName(state),
            _ when Services.GroundEmpowers.OfSound(key) is { } empower => GroundEmpowerName(empower),
            "shield_down" => T("Shield lowered", "Escudo bajado"),
            "reach" => T("Reach ping", "Aviso de alcance"),
            "wall_tone" => T("Wall tone", "Tono de pared"),
            "radar_obstacle" => T("Radar: small obstacle", "Radar: obstáculo pequeño"),
            "enemy" => T("Enemy", "Enemigo"),
            "elite" => T("Magic or rare enemy", "Enemigo mágico o raro"),
            "boss" => T("Unique enemy", "Enemigo único"),
            "friend" => T("Character", "Personaje"),
            "player" => T("Player", "Jugador"),
            "player_down" => T("Player down", "Jugador caído"),
            "radar_wall" => T("Radar: wall", "Radar: pared"),
            "radar_open" => T("Radar: open way", "Radar: camino libre"),
            "radar_exit" => T("Radar: exit", "Radar: salida"),
            "radar_unexplored" => T("Radar: toward unexplored ground", "Radar: hacia terreno sin explorar"),
            Services.Radar.SmallMarkKey => T("Radar: toward unexplored ground that soon ends", "Radar: hacia terreno sin explorar que se acaba pronto"),
            Services.Radar.GoalMarkKey => T("Radar: toward unexplored ground that leads to an exit", "Radar: hacia terreno sin explorar que lleva a una salida"),
            Services.LostHint.LoopName => T("Hint when lost", "Pista si te pierdes"),
            Services.HintTrails.SoundKey => T("Trail followed", "Rastro que sigues"),
            "radar2_wall" => T("Player 2 radar: wall", "Radar del jugador 2: pared"),
            "radar2_open" => T("Player 2 radar: open way", "Radar del jugador 2: camino libre"),
            "radar2_exit" => T("Player 2 radar: exit", "Radar del jugador 2: salida"),
            "radar2_obstacle" => T("Player 2 radar: small obstacle", "Radar del jugador 2: obstáculo pequeño"),
            "bump" => T("Wall bump", "Choque con pared"),
            Services.ItemSoundGroup.Flask => T("Flask on the ground", "Frasco en el suelo"),
            Services.ItemSoundGroup.Equipment => T("Equipment on the ground", "Equipo en el suelo"),
            Services.ItemSoundGroup.Gem => T("Gem on the ground", "Gema en el suelo"),
            "item" => T("Other item on the ground", "Otro objeto en el suelo"),
            "item_rare" => T("Rare item", "Objeto raro"),
            "item_unique" => T("Unique item", "Objeto único"),
            "d4_magic" => T("Diablo IV: magic item", "Diablo IV: objeto mágico"),
            "d4_scroll" => T("Diablo IV: scroll", "Diablo IV: pergamino"),
            "currency" => T("Currency", "Moneda"),
            "gold" => T("Gold", "Oro"),
            "quest_item" => T("Quest item", "Objeto de misión"),
            "chest" => T("Chest", "Cofre"),
            "corpse" => T("Body to search", "Cadáver para registrar"),
            "breakable" => T("Breakable: rock, egg, urn", "Rompible: roca, huevo, urna"),
            "switch" => T("Switch or lever", "Interruptor o palanca"),
            "shrine" => T("Shrine", "Santuario"),
            "ritual" => T("Ritual altar", "Altar de ritual"),
            "exit" => T("Exit", "Salida"),
            "portal" => T("Portal", "Portal"),
            "waypoint" => T("Waypoint", "Punto de ruta"),
            "checkpoint" => T("Checkpoint", "Punto de control"),
            Services.MinimapMarks.StashKind => T("Stash", "Alijo"),
            Services.MinimapMarks.WellKind => T("Well", "Pozo"),
            Services.MinimapMarks.BenchKind => T("Crafting bench", "Mesa de reciclaje"),
            Services.MinimapMarks.ReforgeKind => T("Forgemaster's Bench", "Mesa del Maestro de la forja"),
            Services.MinimapMarks.AnvilKind => T("Verisium Anvil", "Yunque de verisium"),
            Services.MinimapMarks.MapDeviceKind => T("Map Device", "Artefacto de mapas"),
            Services.MinimapMarks.SignKind => T("Sign to read", "Letrero para leer"),
            Services.OpenedWays.Kind => OpenedWay,
            Services.ClosedDoors.Kind => T("Door to open", "Puerta por abrir"),
            Services.PowderBarrels.Kind => PowderBarrel,
            Services.PowderBarrels.LitKind => LitPowderBarrel,
            Services.CueSynth.BarrierSound => T("Closed barrier", "Barrera cerrada"),
            Services.ChaosTrial.LiftSound => T("Trial of Chaos lift", "Ascensor de la Prueba de Caos"),
            Services.LeaguePieces.BreachSound => T("Breach", "Fisura"),
            Services.LeaguePieces.DeliriumSound => T("Delirium mirror", "Espejo del Delirio"),
            Services.LeaguePieces.EssenceSound => T("Essence", "Esencia"),
            Services.LeaguePieces.ExpeditionSound => T("Expedition", "Expedición"),
            Services.LeaguePieces.AbyssSound => T("Abyss", "Abismo"),
            Services.LeaguePieces.SpiritSound => T("Azmeri spirit", "Espíritu azmeri"),
            Services.LeaguePieces.VaalSound => T("Vaal Beacon", "Foco vaal"),
            Services.LeaguePieces.StrongboxSound => T("Strongbox", "Caja fuerte"),
            Services.LeaguePieces.AbyssChestSound => T("Abyssal chest", "Cofre abisal"),
            Services.LeaguePieces.SuppliesChestSound => T("Supplies", "Suministros"),
            Services.LeaguePieces.NotableChestSound => T("Notable chest", "Cofre notable"),
            "npc_quest" => T("Character with a quest", "Personaje con misión"),
            Services.DiscoveryNarrator.SoundKey => T("Discovery", "Descubrimiento"),
            Services.SearchMatchCue.SoundKey => T("Highlighted item", "Objeto resaltado"),
            _ => key,
        };

        /// <summary>Sound glossary: what the sound means (player 2's radar sounds mean what player 1's do), and that left or right plays it.</summary>
        public static string SoundMeaning(string key) => key.Replace("radar2_", "radar_", StringComparison.Ordinal) switch
        {
            "beacon" => T("walk so it sounds in the centre; faster when closer", "camina para oírlo al centro; más rápido al acercarte"),
            Services.TutorialLessons.MessageSound => T("the mod's tutorial is about to speak", "el tutorial del mod va a hablar"),
            Services.TutorialLessons.StepDoneSound => T("a step of the mod's tutorial or a practice is done", "un paso del tutorial del mod o una práctica está hecha"),
            "dodge" => T("a rare or unique monster starts an attack, dodge", "un monstruo raro o único empieza un ataque, esquiva"),
            "unblockable" => T(
                "a rare or unique monster starts an attack that cannot be blocked or parried: only dodging avoids it, the dodge warning follows",
                "un monstruo raro o único empieza un ataque que no se puede bloquear ni parar: solo esquivarlo sirve, luego suena el aviso para esquivar"),
            Services.CueSynth.GameUnblockableSound => T(
                "the game's own sound as a boss flashes red for an attack that cannot be blocked",
                "el sonido del propio juego cuando un jefe brilla en rojo por un ataque que no se puede bloquear"),
            "hazard" => T(
                "repeats while you stand in harmful ground or an enemy's damaging zone, from the side of the nearest safe ground, higher when it is ahead and lower behind: move that way until it stops",
                "se repite mientras pisas suelo peligroso o una zona dañina de un enemigo, desde el lado del suelo seguro más cercano, más aguda si está delante y más grave detrás: muévete hacia allí hasta que pare"),
            Services.HazardZoneWatch.TickSound => T(
                "a trap or harmful ground you are about to walk into, on its side: close where the stick points, or right beside you; quicker as you near it",
                "una trampa o suelo peligroso en el que vas a entrar, de su lado: cerca hacia donde apunta el stick, o justo a tu lado; más rápido al acercarte"),
            "parry" => T(
                "a blow you can parry is coming, from its side: press Parry as it stops dead (only with the Parry skill)",
                "viene un golpe que puedes parar, de su lado: pulsa Parada cuando se corte en seco (solo con la habilidad Parada)"),
            "crosshair" => T("the game's target lands on a living enemy", "el objetivo del juego cae en un enemigo vivo"),
            "shield_up" => T("you raised your shield (Raise Shield, held)", "levantaste el escudo (Levantar escudo, mantenido)"),
            "shield_down" => T("your shield came down", "el escudo bajó"),
            Services.PerfectTimingWatch.SoundKey => T(
                "let go now of the skill you are holding: its Perfect Timing window has opened (Perfect Strike and the like)",
                "suelta ya la habilidad que mantienes: se abrió su ventana de momento perfecto (Golpe perfecto y similares)"),
            "cull" => T(
                "an enemy on that side is low enough for a Culling Strike: 35% life normal, 20% magic, 10% rare, 5% unique",
                "un enemigo de ese lado ya cae con un golpe de gracia: 35% de vida si es normal, 20% mágico, 10% raro, 5% único"),
            "charge_gained" => T(
                "you gained a charge, an infusion or a surge: one tick for each you hold, highest for spirit charges, lowest for endurance; Rage ticks as it fills",
                "ganaste una carga, una infusión o una sobrecarga: un toque por cada una que tienes, más agudo para las de espíritu, más grave para las de aguante; la furia suena al llenarse"),
            "power_charge" => T("you gained a power charge", "ganaste una carga de poder"),
            "combo" => T(
                "Tempest Bell's combo grew: a semitone higher for each point, the first on C; at 4 the bell can ring",
                "subió el combo de la campana de tempestad: un semitono más agudo por cada punto, el primero en do; con 4 ya puede sonar la campana"),
            "charge_lost" => T("you spent one or it ran out; Rage ticks this way as it empties", "gastaste una o se te acabó; la furia suena así al vaciarse"),
            "skill_ready" => T(
                "a skill of yours finished its cooldown and can be used again; its name is said too",
                "una de tus habilidades terminó de recargarse y ya puedes volver a usarla; también se dice su nombre"),
            "deployed" or "tempest_bell" or "ice_crystal" => T(
                "something a skill of yours placed and left standing, such as a bell or a crystal, from where it is; more often as you get closer",
                "algo que una de tus habilidades colocó y dejó en el suelo, como una campana o un cristal, desde donde está; más seguido cuanto más cerca"),
            "state_PrimedForStun" => T(
                "an enemy on that side has enough stun buildup that a heavy hit stuns it (Boneshatter): 40% normal, 50% magic, 60% rare, 70% unique",
                "un enemigo de ese lado ya acumula aturdimiento suficiente para que un golpe fuerte lo aturda (Destrozahuesos): 40% si es normal, 50% mágico, 60% raro, 70% único"),
            _ when Services.GroundEmpowers.OfSound(key) is not null => T(
                "a skill of yours picked up this ground surface and is boosted by it (Cyclone through Ignited, Chilled or Shocked Ground, Blood or Sand)",
                "una de tus habilidades absorbió esta superficie del suelo y se potencia con ella (Ciclón sobre suelo en llamas, helado o electrizado, sangre o arena)"),
            _ when StateOfSound(key) is { } ailment && Services.EnemyStates.IsAilment(ailment) => T(
                "an enemy on that side has just been afflicted with this ailment",
                "un enemigo de ese lado acaba de sufrir este estado alterado"),
            _ when StateOfSound(key) is not null => T(
                "an enemy on that side has just been put in this state; a rare or unique one is named too",
                "un enemigo de ese lado acaba de quedar en este estado; si es raro o único, también se nombra"),
            Services.CueSynth.BlastSound => T(
                "from where a boss about to blow up is (Doryani's Triumph's self-destruct), while you are in its reach; faster as the blow nears",
                "desde donde está un jefe a punto de estallar (la autodestrucción del Triunfo de Doryani), mientras estás a su alcance; más rápido según se acerca el golpe"),
            Services.BossThrowCue.Sound => T(
                "from the scaffolding a boss's boulder should hit (Torvian's, while its priest is at work); quicker while he holds the boulder, struck twice while you stand between him and it",
                "desde el andamio al que debe dar la roca del jefe (el de Torvian, mientras su sacerdote actúa); más seguido mientras sostiene la roca, dos golpes cuando estás entre él y el andamio"),
            Services.StealthCue.Sound => T(
                "while you are in Stealth, a blade drawn from the side of the enemy nearest to detecting you; quicker and louder as you near the distance it sees you from",
                "mientras estás en sigilo, un filo que roza, del lado del enemigo que está más cerca de detectarte; más rápido y fuerte según te acercas a la distancia desde la que te ve"),
            Services.FloodCue.Sound => T(
                "from the side of the nearest edge of the lava flooding a boss's arena (Mektul's molten gold); faster as it nears, from 10 steps; the heartbeat leads to dry ground",
                "del lado del borde más cercano de la lava que inunda la arena (el oro fundido de Mektul); más rápido al acercarse, desde 10 pasos; también desde el frente de las olas de un jefe (Diamora) mientras estás en su franja; el latido lleva a suelo seco"),
            Services.BossRefugeSounds.Lead => T(
                "from the side of the shelter a boss's attack leaves (Asala's barrier against Jamanra's sandstorm); faster as you near it, silent once you are inside",
                "del lado del refugio ante un ataque del jefe (la barrera de Asala ante la tormenta de Jamanra); más rápido al acercarte, callado al estar dentro"),
            Services.TrapWatch.StatueOpenSound => T(
                "a petrifying statue of the Trial of Chaos opening its eyes near you, from where it stands",
                "una estatua petrificadora de la Prueba de Caos que abre los ojos cerca, desde donde está"),
            Services.CueSynth.GazeSound => T(
                "a statue looking at you: a file over stone from its side, quicker and higher as the stone builds; step aside out of its line",
                "una estatua te mira: una lima sobre piedra desde su lado, más rápida y aguda según te petrificas; apártate de lado, fuera de su línea"),
            Services.BossRefugeSounds.Over => T(
                "once, as the attack the shelter kept off is over: you can move freely again",
                "una vez, al terminar el ataque del que protegía el refugio: ya puedes moverte libremente"),
            "weak_point" => T(
                "from the side of the boss's head, not its tail; faster as you near it, slow and soft at the head, silent while it is buried",
                "del lado de la cabeza del jefe, no de la cola; más rápido al acercarte, lento y suave junto a la cabeza, callado mientras está enterrada"),
            "reach" => T(
                "an enemy is close enough to hit in melee, on its side; again once every enemy has stepped back",
                "un enemigo está al alcance cuerpo a cuerpo, de su lado; vuelve a sonar cuando todos se hayan alejado"),
            "radar_obstacle" => T(
                "a rock, tree or pillar standing alone on that side: step round it",
                "una roca, árbol o pilar aislado de ese lado: rodéalo"),
            "wall_tone" => T(
                "with wall tones on, a hiss on the side of a near wall; higher ahead, lower behind, louder when closer",
                "con los tonos de pared activados, un soplo del lado de una pared cercana; más agudo delante, más grave detrás, más fuerte al acercarte"),
            "enemy" or "elite" or "boss" => T("on its side, faster when closer", "a su lado, más rápido al acercarse"),
            "friend" => T("the two nearest characters, each on its side", "los dos personajes más cercanos, cada uno a su lado"),
            "player" => T("the nearest other player, on its side", "el otro jugador más cercano, a su lado"),
            "player_down" => T(
                "a player down, on its side, also off screen and behind walls: go to the body and hold A to revive",
                "un jugador caído, a su lado, también fuera de pantalla y tras paredes: ve hasta su cuerpo y mantén A para revivir"),
            "radar_wall" => T("the way closed on that side", "camino cerrado de ese lado"),
            "radar_open" => T("the way opened again", "el camino se abrió"),
            "radar_exit" => T("an exit, a doorway or a narrow passage on that line", "una salida, una puerta o un paso estrecho en esa línea"),
            "radar_unexplored" => T(
                "an open way or exit followed by two pips: that side leads to ground you have not seen yet",
                "un camino libre o una salida seguidos de dos pitidos: ese lado lleva a terreno que aún no viste"),
            Services.Radar.GoalMarkKey => T(
                "the unexplored ground's sound, then the exit's: that side's unexplored ground is the way to an exit, a boss room or the objective",
                "el sonido de terreno sin explorar y luego el de salida: el terreno sin explorar de ese lado es el camino a una salida, a la sala del jefe o al objetivo"),
            Services.Radar.SmallMarkKey => T(
                "an open way or exit followed by one pip: that side leads to unexplored ground with no way on, a room or a branch that ends",
                "un camino libre o una salida seguidos de un solo pitido: ese lado lleva a terreno sin explorar sin salida, una sala o un ramal que se acaba"),
            Services.LostHint.LoopName => T(
                "for a few seconds after you have walked a while without finding new ground: that side leads on",
                "unos segundos tras andar un rato sin encontrar terreno nuevo: por ese lado se sigue"),
            Services.HintTrails.SoundKey => T(
                "now and then while you follow a trail of the map, a river or a road: the way it goes on",
                "de vez en cuando mientras sigues un rastro del mapa, un río o un camino: por dónde continúa"),
            "bump" => T("you pushed into a wall", "empujaste contra una pared"),
            Services.DiscoveryNarrator.SoundKey => T(
                "a new exit, waypoint, checkpoint or unique monster came into view, with its name",
                "una salida, punto de ruta, punto de control o monstruo único nuevo a la vista, con su nombre"),
            Services.SearchMatchCue.SoundKey => T(
                "the cursor is on an item the stash's or a merchant's search highlights",
                "el cursor está en un objeto que resalta la búsqueda del alijo o de un comerciante"),
            "exit" => T(
                "the nearest one, on its side, repeated faster and louder as you get closer",
                "la más cercana, a su lado, se repite más rápido y más fuerte al acercarte"),
            "portal" or "waypoint" or "checkpoint" or Services.MinimapMarks.MapDeviceKind => T(
                "the nearest one, on its side, without a break; louder when closer, from the centre once you stand on it",
                "el más cercano, a su lado, sin parar; más fuerte al acercarte, al centro cuando estás encima"),
            "chest" or "corpse" or "breakable" => T("every one within about a screen, each on its side", "todos los que hay a una pantalla, cada uno a su lado"),
            Services.OpenedWays.Kind => T(
                "a way that opened on its own: once as it opens, then from where it stands until you have walked to it",
                "un paso que se abrió solo: una vez al abrirse y después desde donde está, hasta que llegues a él"),
            Services.ChaosTrial.LiftSound => T(
                "a lift you can ride in the Trial of Chaos, while it can be ridden; silent once you stand on it",
                "un ascensor de la Prueba de Caos que se puede usar, mientras se puede; calla cuando estás encima"),
            Services.ClosedDoors.Kind => T(
                "a shut door you open with the interact button: the nearest ones, each on its side, until opened",
                "una puerta cerrada que se abre con el botón de interactuar: las más cercanas, cada una a su lado, hasta que la abras"),
            Services.PowderBarrels.Kind => T(
                "a barrel that a burning trail of gunpowder can blow up: the nearest ones, each on its side",
                "un barril que un reguero de pólvora encendido puede hacer explotar: los más cercanos, cada uno a su lado"),
            Services.PowderBarrels.LitKind => T(
                "a powder barrel whose fuse is burning: get away from it",
                "un barril de pólvora con la mecha encendida: aléjate de él"),
            Services.CueSynth.BarrierSound => T(
                "a way kept shut until a quest step opens it (water, a beam, a gate): the nearest one, on its side, in a loop until it opens",
                "un paso cerrado hasta que una misión lo abre (agua, un rayo, una verja): el más cercano, a su lado, en bucle hasta que se abra"),
            _ => T("nearest one on screen, on its side", "el más cercano en pantalla, a su lado"),
        } + T(". Left or right plays it", ". Izquierda o derecha lo reproduce");

        /// <summary>Controls help topics, the settings menu's first group.</summary>
        public static string HelpTitle(string topic) => topic switch
        {
            "help_l3" => T("The L3 button in play", "El botón L3 en el juego"),
            "help_scanner" => T("Scanner", "Escáner"),
            "help_guide" => T("Guide", "Guía"),
            "help_map" => T("A glance at the map", "Vistazo al mapa"),
            "help_menus" => T("Menus", "Menús"),
            _ => T("This menu", "Este menú"),
        };

        public static string HelpText(string topic) => topic switch
        {
            "help_l3" => T(
                "Tap: where the scanner's choice is, or repeat. Double tap: life, mana, states, the boss, the flasks, your level and the area's, your gold, the league encounter (tribute) and how much you have explored. Hold: the screen, the button hints and the skill bar; next to an item, its tooltip, with the Items switch on. Hold a second and a half: this menu. In a hideout with the left-trigger switch on, the left trigger takes L3's place",
                "Toque: dónde está lo elegido en el escáner, o repetir. Doble toque: vida, maná, estados, el jefe, los frascos, tu nivel y el del área, tu oro, el encuentro de liga (tributo) y cuánto has explorado. Mantener: la pantalla, las pistas de botones y la barra de habilidades; junto a un objeto, su descripción, con el interruptor de Objetos activado. Mantener un segundo y medio: este menú. En un escondite, con el interruptor del gatillo izquierdo activado, el gatillo izquierdo hace de L3"),
            "help_scanner" => T(
                "Hold L3 and flick the right stick: up and down change the category, left and right go through it, nearest first. Quest is first: what the objective names. In a hideout with the left-trigger switch on, the left trigger takes L3's place",
                "Mantén L3 y mueve el stick derecho: arriba y abajo cambian de categoría, izquierda y derecha la recorren, de la más cercana a la más lejana. Misión va primero: lo que nombra el objetivo. En un escondite, con el interruptor del gatillo izquierdo activado, el gatillo izquierdo hace de L3"),
            "help_guide" => T(
                "Hold L3 and press the right stick: a ping guides you to the scanner's choice along a free route, turns are named. Again while it guides turns it off. In a hideout with the left-trigger switch on, the left trigger takes L3's place",
                "Mantén L3 y presiona el stick derecho: un ping te guía hacia lo elegido en el escáner por un camino libre, y se nombran los giros. Otra vez mientras guía la apaga. En un escondite, con el interruptor del gatillo izquierdo activado, el gatillo izquierdo hace de L3"),
            "help_map" => T(
                "Hold the left trigger and press the right stick: how much of the area you have explored, the part of the map you are in, the parts with ground left to explore and the nearest unexplored ground with its way. Walking into another part of the map says it by itself. In a hideout with the left-trigger switch on, that chord locks the guide instead",
                "Mantén el gatillo izquierdo y presiona el stick derecho: cuánto has explorado del área, la parte del mapa en la que estás, las partes con terreno por explorar y las zonas sin explorar más cercanas con su camino. Al entrar en otra parte del mapa se dice sola. En un escondite, con el interruptor del gatillo izquierdo activado, esa combinación activa la guía en vez de mirar el mapa"),
            "help_menus" => T(
                "In menus L3 reads the next line of the focused thing, double tap the previous, hold the whole description",
                "En los menús L3 lee la siguiente línea de lo enfocado, doble toque la anterior, mantener la descripción completa") + ". " + InspectHelp,
            _ => T(
                "Right stick up and down move, left and right open a submenu, change a value or play a sound. Tap L3 to go back up one level, tap it at the top to close and save; a double tap closes from anywhere. In a hideout with the left-trigger switch on, the left trigger takes L3's place",
                "Stick derecho arriba y abajo para moverte, izquierda y derecha para abrir un submenú, cambiar un valor o escuchar un sonido. Toca L3 para subir un nivel, y tócalo arriba del todo para cerrar y guardar; un doble toque cierra desde cualquier sitio. En un escondite, con el interruptor del gatillo izquierdo activado, el gatillo izquierdo hace de L3"),
        };

        /// <summary>The settings menu's submenus (D2R submenus, nested), by key.</summary>
        public static string SettingsGroupName(string key) => key switch
        {
            "help" => T("Help", "Ayuda"),
            "character" => T("Your character", "Tu personaje"),
            "combat" => T("Combat", "Combate"),
            "enemies" => T("Enemies", "Enemigos"),
            "bosses" => T("Bosses and enemy states", "Jefes y estados de los enemigos"),
            "defence" => T("Defence", "Defensa"),
            "skills" => T("Charges and skills", "Cargas y habilidades"),
            "fight_quiet" => T("Quiet in fights", "Silencio en combate"),
            "navigation" => T("Navigation", "Navegación"),
            "surroundings" => T("Things and people nearby", "Cosas y personas cercanas"),
            "items" => T("Items", "Objetos"),
            "chat" => T("Chat", "Chat"),
            "speech" => T("Speech priority", "Prioridad de voz"),
            "sound" => T("Sound", "Sonido"),
            "sound_enemies" => T("Enemies, characters and combat", "Enemigos, personajes y combate"),
            "sound_dodge" => T("Dodge and parry", "Esquiva y Parada"),
            "sound_radar" => T("Radar and walls", "Radar y paredes"),
            "sound_beacon" => T("Guide", "Guía"),
            "sound_objects" => T("Objects and places", "Objetos y lugares"),
            "sound_charges" => T("Charges, skills and shield", "Cargas, habilidades y escudo"),
            "tutorial" => T("Tutorial", "Tutorial"),
            "path_of_building" => "Path of Building",
            Services.SettingsMenu.PoBPartsMenu => T("Skill parts and stages", "Partes y etapas de las habilidades"),
            Services.SettingsMenu.PoBFlasksMenu => T("Flasks and charms in use", "Frascos y viales en uso"),
            Services.SettingsMenu.PoBOptionsMenu => T("Path of Building options", "Opciones de Path of Building"),
            Services.SettingsMenu.PoBSkillsMenu => T("Skills in all skills' damage", "Habilidades en el daño de todas las habilidades"),
            "general" => T("General", "General"),
            _ => T("Sound glossary", "Glosario de sonidos"),
        };

        public static string Submenu => T("submenu", "submenú");

        public static string SettingsMenuTitle => T("Mod settings", "Ajustes del mod");

        public static string SettingsMenuClosed => T("Settings saved", "Ajustes guardados");

        /// <summary>"Sonidos de objetos, activado, 14 de 25".</summary>
        public static string SettingLine(string name, string value, int position, int count) => $"{name}, {value}, {ListPosition(position, count)}";

        public static string On => T("on", "activado");

        public static string Off => T("off", "desactivado");

        /// <summary>A language by its own name, as the game's language list shows it.</summary>
        public static string LanguageName(string code) => code switch
        {
            "es" => "Español",
            "en" => "English",
            "pt" => "Português",
            "fr" => "Français",
            "de" => "Deutsch",
            "ru" => "Русский",
            "th" => "ไทย",
            "ja" => "日本語",
            "ko" => "한국어",
            "zh-TW" => "繁體中文",
            _ => T("Same as the game", "Igual que el juego"),
        };

        /// <summary>A choice setting's value: a speech delivery level, else a language.</summary>
        public static string ChoiceName(string value) => value switch
        {
            Services.SpeechPriority.Waits => T("waits its turn", "espera su turno"),
            Services.SpeechPriority.Urgent => T("cuts in when urgent", "interrumpe si es urgente"),
            Services.SpeechPriority.CutsIn => T("cuts in", "interrumpe"),
            Services.SpeechPriority.Holds => T("cuts in and cannot be cut off", "interrumpe y no se corta"),
            Services.LootFilter.All => T("all", "todos"),
            Services.LootFilter.Magic => T("magic or better", "mágicos o mejores"),
            Services.LootFilter.Valuable => T("only currency, gems, quest items, rares and uniques", "solo monedas, gemas, objetos de misión, raros y únicos"),
            Services.EnemySoundSet.Growl => T("growl", "gruñido"),
            Services.EnemySoundSet.Steps => T("footsteps", "pisadas"),
            Services.ItemSoundSet.Game => "Path of Exile 2",
            Services.ItemSoundSet.DiabloIV => "Diablo IV",
            Services.CullThreshold.WithSkill => T("when one of your skills culls", "si una de tus habilidades remata"),
            Services.CullThreshold.Always => T("always", "siempre"),
            Services.CullThreshold.Never => T("never", "nunca"),
            Services.FightState.RaresAndUniques => T("against rares and uniques", "contra raros y únicos"),
            Services.FightState.AnyEnemy => T("against any enemy", "contra cualquier enemigo"),
            Services.PlaceDetail.Brief => T("brief: the ways still to explore", "breve: los caminos por explorar"),
            Services.DialogueLines.UnlessEnglish => T("read, unless the game is in English: then only who speaks", "leer, salvo con el juego en inglés: entonces solo quién habla"),
            Services.PoBEnemy.NoBoss or Services.PoBEnemy.StandardBoss or Services.PoBEnemy.PinnacleBoss or Services.PoBEnemy.UberBoss => PoBBossChoice(value),
            Services.PlaceDetail.Full => T("full: explored ways and dead ends too", "completo: también explorados y sin salida"),
            _ => LanguageName(value),
        };
    }
}
