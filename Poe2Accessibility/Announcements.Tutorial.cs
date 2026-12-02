namespace Poe2Accessibility
{
    using Poe2Accessibility.Services;

    /// <summary>The mod tutorial's words: the start question, each step's pages, the help ladder and the dodge drill (docs/tutorial.md).</summary>
    public static partial class Announcements
    {
        public static string TutorialQuestion => T(
            "Do you want the mod's tutorial? It teaches you to play by ear alongside the game's. To answer, hold the left trigger and flick the right stick twice: up yes, down not now, right never ask again",
            "¿Quieres el tutorial del mod? Te enseña a jugar de oído junto al del juego. Para contestar, mantén el gatillo izquierdo y mueve el stick derecho dos veces: arriba sí, abajo ahora no, derecha no volver a preguntar");

        /// <summary>After the first flick: the answer the second one confirms.</summary>
        public static string TutorialArmed(StartAnswer answer) => answer switch
        {
            StartAnswer.Yes => T("Up: yes. Again to confirm", "Arriba: sí. Otra vez para confirmar"),
            StartAnswer.NotNow => T("Down: not now. Again to confirm", "Abajo: ahora no. Otra vez para confirmar"),
            _ => T("Right: never ask again. Again to confirm", "Derecha: no volver a preguntar. Otra vez para confirmar"),
        };

        public static string TutorialAnswered(StartAnswer answer) => answer switch
        {
            StartAnswer.Yes => T(
                "Tutorial on. To turn it off: hold L3 for a second and a half, then Tutorial",
                "Tutorial activado. Para quitarlo: mantén L3 segundo y medio, y Tutorial"),
            StartAnswer.NotNow => T("Not now. Asked again next time", "Ahora no. Te lo preguntaré la próxima vez"),
            _ => T(
                "The question will not come again for any character. It is turned back on in the mod's menu, Tutorial",
                "No se volverá a preguntar con ningún personaje. Se vuelve a activar en el menú del mod, Tutorial"),
        };

        /// <summary>The wounded man's first page: his tap, heard now, and his side.</summary>
        /// <summary>The chest's page, its sound already heard: where it is, then what it is.</summary>
        public static string TutorialChestHere(string? side) => side is null
            ? T("That sound you hear is a chest. Each chest nearby sounds like that, from its side",
                "Ese sonido que oyes es un cofre. Cada cofre cercano suena así, desde su lado")
            : T($"That sound you hear is a chest, {side}. Each chest nearby sounds like that, from its side",
                $"Ese sonido que oyes es un cofre, {side}. Cada cofre cercano suena así, desde su lado");

        public static string TutorialManHere(string? side) => side is null
            ? T("That tap you hear is the wounded man. Each person nearby taps like that, from where they stand",
                "Ese toque que oyes es el hombre herido. Cada persona cercana suena así, desde donde está")
            : T($"That tap you hear is the wounded man, {side}. Each person nearby taps like that, from where they stand",
                $"Ese toque que oyes es el hombre herido, {side}. Cada persona cercana suena así, desde donde está");

        /// <summary>A radar ray's side in words, as the hints say them.</summary>
        public static string RadarSide(Services.RadarSynth.Direction direction) => HintSides[direction switch
        {
            Services.RadarSynth.Direction.Right => 0,
            Services.RadarSynth.Direction.UpRight => 1,
            Services.RadarSynth.Direction.Up => 2,
            Services.RadarSynth.Direction.UpLeft => 3,
            Services.RadarSynth.Direction.Left => 4,
            Services.RadarSynth.Direction.DownLeft => 5,
            Services.RadarSynth.Direction.Down => 6,
            _ => 7,
        }];

        /// <summary>The guided walk asks for a radar sound: the way to walk when the radar knows one.</summary>
        public static string RadarGo(Services.RadarKind kind, string? side) => (kind, side) switch
        {
            (Services.RadarKind.Wall, { } way) => T($"Walk {way}: there is a wall. Listen to how it sounds as you get close", $"Camina {way}: hay una pared. Escucha cómo suena al acercarte"),
            (Services.RadarKind.Wall, _) => T("Walk toward a wall and listen to how it sounds as you get close", "Camina hacia una pared y escucha cómo suena al acercarte"),
            (Services.RadarKind.Exit, { } exit) => T($"Walk {exit}: there is a way out to another space. Listen to its sound", $"Camina {exit}: hay una salida a otro espacio. Escucha su sonido"),
            _ => T("Walk along a wall until it ends: the floor that goes on sounds different", "Camina junto a una pared hasta que se acabe: el suelo que sigue suena distinto"),
        };

        /// <summary>The walk's end where the radar has no way out to sound: where the way goes on.</summary>
        public static string RadarWayOn(string side) => T($"The way goes on {side}: walk there", $"El camino sigue {side}: camina hacia allí");

        /// <summary>A radar sound just heard for the first time in the walk: "Eso es una pared, a la derecha"; the pips once.</summary>
        public static string RadarHeard(Services.RadarKind? kind, string side, bool pips) => Sentences(new[]
        {
            kind switch
            {
                Services.RadarKind.Wall => T($"That is a wall, {side}", $"Eso es una pared, {side}"),
                Services.RadarKind.Open => T($"That is open floor that goes on, {side}", $"Eso es suelo abierto que sigue, {side}"),
                Services.RadarKind.Exit => T($"That is a way out to another space, {side}", $"Eso es una salida a otro espacio, {side}"),
                _ => string.Empty,
            },
            pips ? T("The pips at its end: ground not explored yet that way", "Los pitidos al final: por ahí hay terreno sin explorar") : string.Empty,
        });

        /// <summary>The Riverbank's lessons over: the last ones wait in the camp.</summary>
        /// <summary>The camp's scanner waits for the map glance, asked again while it is not tried.</summary>
        public static string TutorialMapTry => T("Try the map first: hold LT and press the right stick", "Prueba antes el mapa: mantén LT y presiona el stick derecho");

        /// <summary>The way into the camp heard at the Riverbank's end: the sound of a way to another map.</summary>
        public static string TutorialExitHere(string? side) => side is { Length: > 0 }
            ? T($"That sound, {side}, is a way to another map: through it you reach the camp", $"Ese sonido, {side}, es una salida a otro mapa: por ella se llega al campamento")
            : T("That sound is a way to another map: through it you reach the camp", "Ese sonido es una salida a otro mapa: por ella se llega al campamento");

        public static string TutorialCampNext => T("The mod's last lessons are in the camp: follow the road there", "Las últimas lecciones del mod, en el campamento: sigue el camino hasta él");

        /// <summary>Said with the dodge warning during the tutorial's fights.</summary>
        public static string DodgeNow => T("Dodge!", "¡Esquiva!");

        /// <summary>The start room waits for a first move before the game's objective: said so the game is not taken for hung.</summary>
        public static string TutorialMoveToBegin => T(
            "The game waits for you to move: push the left stick to begin",
            "El juego espera a que te muevas: mueve el stick izquierdo para empezar");

        /// <summary>A lesson page by its key (<see cref="TutorialLessons"/>); the sound, if any, follows it.</summary>
        public static string TutorialPage(string key) => key switch
        {
            "radar_intro" => T(
                "The radar tells the ground around you as you walk, each sound from its side. Let's hear it walking",
                "El radar te dice el terreno a tu alrededor al caminar, cada sonido desde su lado. Vamos a oírlo caminando"),
            "radar_tones" => T(
                "If you prefer, wall tones hiss louder as a wall closes in. In the mod's menu, hold L3: Things and people nearby, Wall tones",
                "Si lo prefieres, los tonos de pared soplan más fuerte al acercarte a una pared. En el menú del mod, manteniendo L3: Cosas y personas cercanas, Tonos de pared"),
            Services.TutorialLessons.ManHerePage => TutorialManHere(null),
            Services.TutorialLessons.ChestHerePage => TutorialChestHere(null),
            "man_walk" => T("Walk toward the tap until the game names him, then A to talk", "Camina hacia el toque hasta que el juego lo nombre, y A para hablar"),
            "chest_open" => T("Follow it until the game names it, then A to open it", "Síguelo hasta que el juego lo nombre, y A para abrirlo"),
            "barrier_sound" => T("A way the game keeps shut sounds like this", "Un paso que el juego mantiene cerrado suena así"),
            "barrier_opened" => T("Once open, the place sounds like this for a while: the way on", "Al abrirse, el sitio suena así un rato: por ahí se sigue"),
            "combat_wait" => T("Before going on, stay here a moment: enemies wait past this way. First, how they sound", "Antes de seguir, quédate aquí un momento: pasado este paso esperan enemigos. Primero, cómo suenan"),
            "barrier_step" => T("It opens when you do what the game's objective asks", "Se abre cuando haces lo que pide el objetivo del juego"),
            "enemy_sound" => T("Each enemy sounds like this on its side, faster when closer", "Cada enemigo suena así a su lado, más rápido al acercarse"),
            "elite_sound" => T("A magic or rare one, like this", "Uno mágico o raro, así"),
            "crosshair_sound" => T("Aim with the right stick: this blip means the aim is on an enemy. Attack then", "Apunta con el stick derecho: este pitido dice que apuntas a un enemigo. Ataca entonces"),
            "reach_sound" => T("An enemy close enough to hit in melee sounds like this, on its side", "Un enemigo al alcance de tu golpe cuerpo a cuerpo suena así, de su lado"),
            "boss_sound" => T("A boss, a unique enemy, sounds like this", "Un jefe, un enemigo único, suena así"),
            "dodge_sound" => T("This is the dodge warning", "Este es el aviso para esquivar"),
            "combat_go" => T("In the tutorial's fights the mod also says \"Dodge!\" with it. Go on now", "En las peleas del tutorial, el mod dirá además «¡Esquiva!» con él. Ya puedes seguir avanzando"),
            "drill_sound" => T("Dodge practice. This is the dodge warning", "Práctica de esquiva. Este es el aviso para esquivar"),
            "drill_how" => T(
                "It sounds on the side of the attack, half a second before the blow. Roll away from it: the left stick to the other side, and B",
                "Suena del lado del ataque, medio segundo antes del golpe. Rueda lejos de él: el stick izquierdo al otro lado, y B"),
            "drill_unblockable" => T(
                "When these two low stabs come before the warning, the attack cannot be blocked or parried: only a roll avoids it",
                "Si antes del aviso suenan estos dos golpes graves, el ataque no se puede bloquear ni parar: solo rodar lo evita"),
            "drill_unblockable_game" => T(
                "The game warns too, with this sound of its own, as the boss flashes red",
                "El juego también avisa, con este sonido suyo, cuando el jefe brilla en rojo"),
            "miller_dodge" => T(
                "The Miller's attacks give the dodge warning: roll away when you hear it. Some come with the two low stabs: those only a roll avoids",
                "Los ataques del Molinero dan el aviso para esquivar: rueda lejos al oírlo. Algunos traen los dos golpes graves: esos solo se evitan rodando"),
            "passive_point" => T("The mod reads the tree: the left stick moves between nodes, each said with its links", "El mod lee el árbol: el stick izquierdo pasa de nodo en nodo, cada uno con sus enlaces"),
            "town_safe" => T("A camp is safe: no enemies. A good place for the last tools", "Un campamento es seguro: no hay enemigos. Buen sitio para las últimas herramientas"),
            "map_glance" => T(
                "To know the map, hold LT and press the right stick: it says how much you explored, where you are and what is left to explore. Try it now",
                "Para conocer el mapa, mantén LT y presiona el stick derecho: dice cuánto has explorado, dónde estás y qué queda por explorar. Pruébalo ahora"),
            "quest_sound" => T("This ring sounds from a character with a quest for you", "Este timbre suena desde un personaje con una misión para ti"),
            "scanner" => T(
                "When the ear is not enough, the scanner: hold L3 and flick the right stick; up and down change category, left and right go through it",
                "Cuando el oído no basta, el escáner: mantén L3 y mueve el stick derecho; arriba y abajo cambian de categoría, izquierda y derecha la recorren"),
            "guide" => T("Then hold L3 and press the right stick: this ping guides you to it", "Luego mantén L3 y presiona el stick derecho: este ping te guía hasta allí"),
            _ => TutorialGuideTry("Renly"),
        };

        /// <summary>The camp's last page: the guide on the quest giver, by the game's name for him in the client's language.</summary>
        public static string TutorialGuideTry(string name) => T(
            $"Try it: find {name} with the scanner, among the characters, and let the guide take you. He has a quest and your first skill gem",
            $"Pruébalo: busca a {name} con el escáner, entre los personajes, y deja que la guía te lleve. Tiene una misión y tu primera gema de habilidad");

        public static string TutorialStepDone => T("Done", "Hecho");

        /// <summary>A lesson under way while the player walks away from it (TutorialService.RemindIfLeaving).</summary>
        public static string TutorialPagesLeft(int pages) => pages == 1
            ? T("Wait: one more page of this lesson. Stay here to hear it", "Espera: queda una página de esta lección. Quédate aquí para oírla")
            : T($"Wait: {pages} more pages of this lesson. Stay here to hear them", $"Espera: quedan {pages} páginas de esta lección. Quédate aquí para oírlas");

        public static string TutorialFinished => T(
            "Mod tutorial finished. The practices stay in the mod's menu, Tutorial",
            "Tutorial del mod terminado. Las prácticas siguen en el menú del mod, Tutorial");

        public static string TutorialListenFor => T("Listen for this sound", "Escucha este sonido");

        public static string TutorialLostHint => T("This sound leads toward ground you have not explored", "Este sonido lleva hacia terreno sin explorar");

        public static string TutorialScannerHint => T(
            "If you cannot find it, the scanner: hold L3 and flick the right stick, up for the categories",
            "Si no lo encuentras, el escáner: mantén L3 y mueve el stick derecho, arriba para las categorías");

        public static string DrillVerdictLine(DrillVerdict verdict) => verdict switch
        {
            DrillVerdict.InTime => T("In time", "A tiempo"),
            DrillVerdict.Early => T("Early", "Pronto"),
            DrillVerdict.Late => T("Late", "Tarde"),
            _ => T("No dodge", "Sin esquivar"),
        };

        public static string DrillRound(int inTime, bool passed) => passed
            ? T($"{inTime} of {DodgeDrill.Trials} in time. Practice passed", $"{inTime} de {DodgeDrill.Trials} a tiempo. Práctica superada")
            : T($"{inTime} of {DodgeDrill.Trials} in time. Another round soon", $"{inTime} de {DodgeDrill.Trials} a tiempo. Otra ronda en un momento");

        public static string DrillOverUnpassed(int inTime) => T($"{inTime} of {DodgeDrill.Trials} in time. Practice over", $"{inTime} de {DodgeDrill.Trials} a tiempo. Práctica terminada");

        public static string DrillStopped => T("Practice stopped: an enemy is near", "Práctica detenida: hay un enemigo cerca");

        /// <summary>The drill goes on once calm is back.</summary>
        public static string DrillResumed => T("The practice goes on", "Sigue la práctica");

        public static string RadarPracticeDone => T("Radar practice done", "Práctica del radar terminada");

        public static string PracticeQueued => T("It starts once the menu is closed and all is calm", "Empieza al cerrar el menú, cuando haya calma");

        /// <summary>The mod menu's tutorial actions, by key.</summary>
        public static string TutorialActionName(string key) => key switch
        {
            "tutorial_character" => T("This character's tutorial", "Tutorial de este personaje"),
            "practice_radar" => T("Radar practice", "Práctica del radar"),
            _ => T("Dodge practice", "Práctica de esquiva"),
        };

        public static string PracticeHint => T("left or right starts it", "izquierda o derecha la empieza");

        public static string PracticeRunningHint => T("running; left or right stops it", "en curso; izquierda o derecha la detiene");

        public static string PracticeStopped(bool radar) => radar
            ? T("Radar practice stopped", "Práctica del radar detenida")
            : T("Dodge practice stopped", "Práctica de esquiva detenida");

        public static string NoCharacter => T("no character", "sin personaje");
    }
}
