namespace Poe2Accessibility
{
    using Poe2Accessibility.Services;

    /// <summary>The mod tutorial's words: the start question, each step's pages, the help ladder and the dodge drill (docs/tutorial.md).</summary>
    public static partial class Announcements
    {
        public static string TutorialQuestion => T(
            "Mod tutorial: it follows the game's and adds how to do each step by ear. Hold the left trigger and flick the right stick twice: up yes, down not now, right never ask again",
            "Tutorial del mod: sigue al del juego y añade cómo hacer cada paso de oído. Mantén el gatillo izquierdo y mueve el stick derecho dos veces: arriba sí, abajo ahora no, derecha no volver a preguntar");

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

        /// <summary>A lesson page by its key (<see cref="TutorialLessons"/>); the sound, if any, follows it.</summary>
        public static string TutorialPage(string key) => key switch
        {
            "radar_wall" => T("The radar tells the ground around you as you walk. A wall close by sounds like this", "El radar te dice el terreno a tu alrededor al caminar. Una pared cerca suena así"),
            "radar_open" => T("Open floor that goes on, like this", "Suelo abierto que sigue, así"),
            "radar_exit" => T("A way out to another space, like this", "Una salida hacia otro espacio, así"),
            "radar_unexplored" => T("Pips at the end: ground you have not explored yet", "Pitidos al final: terreno que aún no has explorado"),
            "radar_walk" => T(
                "Each sound comes from its side. Walk until you hear a way out, and go through it",
                "Cada sonido viene de su lado. Camina hasta oír una salida, y crúzala"),
            "man_sound" => T("Each person nearby taps like this, from where they stand", "Cada persona cercana suena con este toque, desde donde está"),
            "man_walk" => T("Walk toward the tap until the game names him, then A to talk", "Camina hacia el toque hasta que el juego lo nombre, y A para hablar"),
            "chest_sound" => T("A chest sounds like this, from its side", "Un cofre suena así, desde su lado"),
            "chest_open" => T("Follow it until the game names it, then A to open it", "Síguelo hasta que el juego lo nombre, y A para abrirlo"),
            "barrier_sound" => T("A way the game keeps shut sounds like this", "Un paso que el juego mantiene cerrado suena así"),
            "barrier_step" => T("It opens when you do what the game's objective asks", "Se abre cuando haces lo que pide el objetivo del juego"),
            "enemy_sound" => T("Each enemy sounds like this on its side, faster when closer", "Cada enemigo suena así a su lado, más rápido al acercarse"),
            "elite_sound" => T("A magic or rare one, like this", "Uno mágico o raro, así"),
            "crosshair_sound" => T("Aim with the right stick: this blip means the aim is on an enemy. Attack then", "Apunta con el stick derecho: este pitido dice que apuntas a un enemigo. Ataca entonces"),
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
                "The Miller's attacks give the warning you practised: roll away when you hear it. Some come with the two low stabs: those only a roll avoids",
                "Los ataques del Molinero dan el aviso que practicaste: rueda lejos al oírlo. Algunos traen los dos golpes graves: esos solo se evitan rodando"),
            "passive_point" => T("The mod reads the tree: the right stick moves between nodes, each said with its links", "El mod lee el árbol: el stick derecho pasa de nodo en nodo, cada uno con sus enlaces"),
            "town_safe" => T("A camp is safe: no enemies. A good place for the last two tools", "Un campamento es seguro: no hay enemigos. Buen sitio para las dos últimas herramientas"),
            "scanner" => T(
                "When the ear is not enough, the scanner: hold L3 and flick the right stick; up and down change category, left and right go through it",
                "Cuando el oído no basta, el escáner: mantén L3 y mueve el stick derecho; arriba y abajo cambian de categoría, izquierda y derecha la recorren"),
            "guide" => T("Then hold L3 and press the right stick: this ping guides you to it", "Luego mantén L3 y presiona el stick derecho: este ping te guía hasta allí"),
            _ => T("Try it: pick someone in the camp and let the guide take you", "Pruébalo: elige a alguien del campamento y deja que la guía te lleve"),
        };

        public static string TutorialStepDone => T("Done", "Hecho");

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

        public static string RadarPracticeDone => T("Way out crossed. Radar practice done", "Salida cruzada. Práctica del radar terminada");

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
