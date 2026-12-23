namespace Poe2Accessibility
{
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>Spoken strings of the guide beacon, vitals, target and text fields (same translatable layer).</summary>
    public static partial class Announcements
    {
        /// <summary>A resistance as the sheet gives it: "27%", and what it would be without its cap when that differs.</summary>
        public static string Resistance(int value, int uncapped) =>
            uncapped == value ? $"{value}%" : T($"{value}%, uncapped {uncapped}%", $"{value}%, sin tope {uncapped}%");

        /// <summary>A skill bar set when the game gives no title for it.</summary>
        public static string SkillSetTitle(int set) =>
            set == 0 ? T("Primary skill set", "Set de habilidades principal") : T("Secondary skill set", "Set de habilidades secundario");

        /// <summary>
        ///     One set of the skill bar in screen order, the free buttons together at the end:
        ///     "Primary skill set: RT, Fragmentation Rounds. X, Basic Bolt. Empty: LB, Y".
        /// </summary>
        public static string SkillSet(string title, IEnumerable<(string Button, string Bound)> bindings)
        {
            var bound = new List<string>();
            var free = new List<string>();
            foreach (var (button, name) in bindings)
            {
                if (name.Length > 0)
                {
                    bound.Add($"{button}, {name}");
                }
                else
                {
                    free.Add(button);
                }
            }

            if (free.Count > 0)
            {
                bound.Add($"{T("Empty", "Vacío")}: {string.Join(", ", free)}");
            }

            return $"{title}: {string.Join(". ", bound)}";
        }

        /// <summary>How much of the area's reachable ground has been seen, for the vitals readout (D2R): "Explorado 40 por ciento".</summary>
        public static string Explored(int percent) => T($"Explored {percent} percent", $"Explorado {percent} por ciento");

        /// <summary>"Left of what you found: 2 rare monsters, 1 strongbox" — what the minimap still marks to do; nothing left says so.</summary>
        public static string MapLeft(int rares, int uniques, int strongboxes, int shrines)
        {
            var parts = new System.Collections.Generic.List<string>();
            AddCount(parts, rares, T("rare monster", "monstruo raro"), T("rare monsters", "monstruos raros"));
            AddCount(parts, uniques, T("unique monster", "monstruo único"), T("unique monsters", "monstruos únicos"));
            AddCount(parts, strongboxes, T("strongbox", "cofre fuerte"), T("strongboxes", "cofres fuertes"));
            AddCount(parts, shrines, T("shrine", "santuario"), T("shrines", "santuarios"));
            var list = string.Join(", ", parts);
            return parts.Count == 0
                ? T("Nothing left of what you found", "Nada pendiente de lo descubierto")
                : T($"Left of what you found: {list}", $"Pendiente de lo descubierto: {list}");
        }

        private static void AddCount(System.Collections.Generic.List<string> parts, int count, string one, string many)
        {
            if (count > 0)
            {
                parts.Add($"{count} {(count == 1 ? one : many)}");
            }
        }

        /// <summary>The text field closed: what it holds now, so the player knows editing ended.</summary>
        public static string EditFinished(string value) => value.Length > 0
            ? T($"{value}, editing done", $"{value}, edición terminada")
            : T("Editing done, field empty", "Edición terminada, campo vacío");

        /// <summary>The creation screen opens with no class highlighted: A does nothing before the stick moves.</summary>
        public static string CreationClassHelp => T(
            "Choose your class: move the left stick, then press A.",
            "Elige tu clase: mueve el stick izquierdo y pulsa A.");

        /// <summary>
        ///     Character creation's name step: the field takes typing at once and the stick only moves once B has left it;
        ///     Enter, or A on Continue, creates the character. The name's limits are the game's, measured live 2026-11-06.
        /// </summary>
        public static string CreationNameHelp => T(
            "Type the name: 3 to 23 letters or underscores, no numbers or spaces. Enter creates the character. B leaves the field; the left stick then moves between name, league and Continue, and A on the name types again.",
            "Escribe el nombre: de 3 a 23 letras o guiones bajos, sin números ni espacios. Intro crea el personaje. B sale del campo; luego el stick izquierdo pasa por nombre, liga y Continuar, y A en el nombre vuelve a escribir.");

        /// <summary>Character selection's filter: only a stick glyph beside it says how to reach it.</summary>
        public static string LeagueFilterHint => T("League filter, left stick click", "Filtro de liga, clic del stick izquierdo");

        /// <summary>The login's globe button: only a glyph beside it shows its button.</summary>
        public static string PatchNotesHint => T("Patch notes in the web browser, LB", "Notas del parche en el navegador, LB");

        /// <summary>The login screen drawn for the keyboard and mouse (a first start of the game): what turns the controller on.</summary>
        public static string ControllerPrompt => T(
            "The game is waiting for the keyboard and mouse. Press a button on the controller to play with it.",
            "El juego espera teclado y ratón. Pulsa un botón del mando para jugar con él.");

        /// <summary>The account window's name field, which takes no focus until its button opens it (ScreenNarrator.Account).</summary>
        public static string AccountNameField(string caption, string button) =>
            T($"{caption}, edit field, {button} to type it", $"{caption}, campo de texto, {button} para escribirlo");

        /// <summary>Inside the account-name field: the game's own keyboard shows nothing on a PC, and B leaves the whole window.</summary>
        public static string AccountNameHelp(string create, string close) => T(
            $"Type the account name on the keyboard. {create} creates the account; {close} closes this window.",
            $"Escribe el nombre de la cuenta con el teclado. {create} crea la cuenta; {close} cierra esta ventana.");

        /// <summary>The account window's way out, which it shows no glyph for.</summary>
        public static string AccountClose => T("Close", "Cerrar");

        /// <summary>
        ///     Link Account shows a web address to open in a browser (1.0): put in the clipboard, or read out when that failed
        ///     (<paramref name="shownLink"/> not empty).
        /// </summary>
        public static string AccountLink(string shownLink) => shownLink.Length == 0
            ? T(
                "Link account: the game shows a web link, now copied to the clipboard. Paste it into a web browser, log in to your Path of Exile account there, then come back to the game.",
                "Vincular cuenta: el juego muestra un enlace web, ya copiado al portapapeles. Pégalo en un navegador, inicia sesión allí con tu cuenta de Path of Exile y vuelve al juego.")
            : T(
                $"Link account: open this web link in a browser and log in to your Path of Exile account there: {shownLink}",
                $"Vincular cuenta: abre este enlace web en un navegador e inicia sesión allí con tu cuenta de Path of Exile: {shownLink}");

        /// <summary>Why a press on the name step did nothing; the game says none of it.</summary>
        public static string ForCreation(Services.CreationAdvice advice) => advice switch
        {
            Services.CreationAdvice.TypeOnTheName => T("Not typing: go to the name and press A.", "No estás escribiendo: ve al nombre y pulsa A."),
            Services.CreationAdvice.CheckNameInput => T(
                "If the Steam keyboard is open, confirm the name there first. Use 3 to 23 letters or underscores.",
                "Si está abierto el teclado de Steam, confirma allí el nombre primero. Usa de 3 a 23 letras o guiones bajos."),
            Services.CreationAdvice.NameFull => T("Name full: 23 characters at most.", "Nombre completo: máximo 23 caracteres."),
            Services.CreationAdvice.NameTooShort => T("Name too short: at least 3 letters. Continue stays off until then.", "Nombre demasiado corto: mínimo 3 letras. Continuar sigue desactivado hasta entonces."),
            Services.CreationAdvice.HowToFinish => T("To create the character: Enter, or B and then A on Continue.", "Para crear el personaje: Intro, o B y luego A en Continuar."),
            _ => string.Empty,
        };

        /// <summary>A world map pin's monster level, when the game's own words are not in the table (they normally are).</summary>
        public static string PinLevel(int level) => T($"Monster level: {level}", $"Nivel de monstruos: {level}");

        /// <summary>A town pin's kind, when the game's own word is not in the table.</summary>
        public static string PinTown => T("Town", "Pueblo");

        /// <summary>After the name of something the world map draws within an area: done, or pending with the legend's word for its picture.</summary>
        public static string MapContentState(bool done, string kind) =>
            done ? ", " + MapContentDone : (kind.Length > 0 ? ", " + kind : string.Empty) + ", " + MapContentPending;

        /// <summary>An area behind a travel map's stop with its state ("Madrigueras volcánicas, sin visitar").</summary>
        public static string MapAreaOf(string place, Services.MapAreaState state) => place + ": " + MapArea(state);

        /// <summary>
        ///     A thing the world map draws within an area and what kind it is, in the legend's words ("Embattled Trove, a Notable
        ///     Chest"): with a comma alone it was heard as two things (a player, 2026-12-12).
        /// </summary>
        public static string MapThingKind(string name, string kind) => "aeiou".Contains(char.ToLowerInvariant(kind[0]), System.StringComparison.Ordinal)
            ? T($"{name}, an {kind}", $"{name}, de tipo {kind}")
            : T($"{name}, a {kind}", $"{name}, de tipo {kind}");

        /// <summary>
        ///     What the world map draws within an area, the state once and first ("Pending: Una's Hut. Crop Circle, Rare Monster
        ///     Encounter"): after each name it came too late and over and over (a player, 2026-12-12). A state with nothing is left out.
        /// </summary>
        public static System.Collections.Generic.IReadOnlyList<string> MapThings(System.Collections.Generic.IReadOnlyCollection<string> pending,
            System.Collections.Generic.IReadOnlyCollection<string> completed) => new[]
            {
                pending.Count > 0 ? T($"Pending: {Sentences(pending)}", $"Pendiente: {Sentences(pending)}") : string.Empty,
                completed.Count > 0 ? T($"Completed: {Sentences(completed)}", $"Completado: {Sentences(completed)}") : string.Empty,
            }.Where(part => part.Length > 0).ToList();

        /// <summary>A travel map's marker whose name the game's tables got wrong: the place it leads to.</summary>
        public static string MapMisnamed(string place) => T($"The game misnames it: this is {place}", $"El juego la nombra mal: es {place}");

        private static string MapContentDone => T("completed", "completado");

        private static string MapContentPending => T("pending", "pendiente");

        /// <summary>What the world map's picture of an area says: never entered, entered, or with its waypoint active.</summary>
        public static string MapArea(Services.MapAreaState state) => state switch
        {
            Services.MapAreaState.Unknown => T("Not visited", "Sin visitar"),
            Services.MapAreaState.Visited => T("Visited, no active waypoint", "Visitada, sin transportador activo"),
            Services.MapAreaState.Entered => T("Visited", "Visitada"),
            Services.MapAreaState.Waypoint => T("Visited, waypoint active", "Visitada, transportador activo"),
            _ => string.Empty,
        };

        /// <summary>
        ///     The same mark on the pin under the cursor, said just before whether the area was entered: "Quest location. Visited"
        ///     was heard as if the quest were done there, and "leads here" as if it ended there (a player, whose words these are, 2026-12-12).
        /// </summary>
        public static string QuestMarkerHere(System.Collections.Generic.IEnumerable<string> quests)
        {
            var named = string.Join(", ", quests);
            return named.Length == 0 ? T("Quest marker here", "Marcador de misión aquí") : T($"Quest marker here: {named}", $"Marcador de misión aquí: {named}");
        }

        /// <summary>
        ///     An act's map as it opens, after its title and act (<see cref="Services.MapOpening"/>): "You are in Tomb of the Consort.
        ///     Pending: Embattled Trove. Completed: Asinia, the Praetor's Consort. Quest markers: Ogham Village. Hunting Grounds. Gold:
        ///     3,947, supplies: 31, army power: 223". A part with nothing in it is left out. The names are sentences apart, as many
        ///     hold a comma.
        /// </summary>
        public static string MapOpened(Services.MapHere here, System.Collections.Generic.IReadOnlyList<string> questPlaces,
            System.Collections.Generic.IReadOnlyList<(string Unit, string Amount)> resources) => Sentences(new[]
            {
                here.Area.Length > 0 ? T($"You are in {here.Area}", $"Estás en {here.Area}") : string.Empty,
                Sentences(MapThings(here.Pending, here.Completed)),
                ConnectedTo(here.Connected),
                QuestMarkers(questPlaces),
                Capitalised(string.Join(", ", resources.Select(each => TableCell(each.Unit, each.Amount)))),
            }.Where(part => part.Length > 0));

        /// <summary>The places the shown map marks for the quests in hand, empty for none.</summary>
        public static string QuestMarkers(System.Collections.Generic.IReadOnlyList<string> places) =>
            places.Count > 0 ? T($"Quest markers: {Sentences(places)}", $"Marcadores de misión: {Sentences(places)}") : string.Empty;

        /// <summary>Words drawn on the map itself, which say nothing of the way: named for what they are, so they are not taken for news.</summary>
        public static string MapInscription(string text) => T($"Map inscription: {text}", $"Inscripción del mapa: {text}");

        /// <summary>
        ///     For a marked place under the cursor with no active waypoint of its own, the areas to teleport to, fewest exits away
        ///     ("Closest teleport: Hunting Grounds, 2 areas away"); empty when its own is active or the way is not known.
        /// </summary>
        public static string ClosestTeleport(Services.QuestMark mark)
        {
            if (mark.Steps <= 0)
            {
                return mark.Steps == Services.QuestMark.NoneNear ? T("No active waypoint near it", "Ningún transportador activo cerca") : string.Empty;
            }

            var names = string.Join(T(" or ", " o "), mark.Waypoints);
            var far = mark.Steps == 1 ? T("one area away", "a una zona") : T($"{mark.Steps} areas away", $"a {mark.Steps} zonas");
            return T($"Closest teleport: {names}, {far}", $"Transportador más cercano: {names}, {far}");
        }

        /// <summary>
        ///     After an area's pin, the areas it connects to that the map draws, by name alone (the user, 2026-12-19): "Connected to:
        ///     Ziggurat Encampment, Infested Barrens, The Matlan Waterways and The Venom Crypts". Empty for none.
        /// </summary>
        public static string ConnectedTo(System.Collections.Generic.IReadOnlyList<string> names) =>
            names.Count == 0 ? string.Empty : T($"Connected to: {And(names)}", $"Conecta con: {And(names)}");

        /// <summary>A quest of the map's list (Square), said by the places its mark is on, as the ring the game draws there.</summary>
        public static string QuestMarkedOn(System.Collections.Generic.IEnumerable<string> places)
        {
            var named = string.Join(T(" and ", " y "), places);
            return T($"marked on {named}", $"marcada en {named}");
        }

        /// <summary>An exit's own hint: holding the interact button offers its options (a new instance).</summary>
        public static string HoldForOptions(string button) => T($"hold {button} for options", $"mantén {button} para opciones");

        /// <summary>What holding the interact button does on an NPC, in the game's own words for it ("hold A, Mission Map").</summary>
        public static string HoldTo(string button, string action) => T($"hold {button}, {action}", $"mantener {button}, {action}");

        /// <summary>A strongbox's own gamepad hint (<c>GamepadInteractInfoStrongboxAltOnly</c>): holding the interact button applies currency instead of opening it.</summary>
        public static string HoldToApplyCurrency(string button) => T($"hold {button} to apply currency", $"mantén {button} para aplicar objetos monetarios");

        /// <summary>A tiered orb whose icon does not tell which of its tiers a button spends.</summary>
        public static string TierUnknown(string name) => T($"{name}, tier unknown", $"{name}, nivel desconocido");

        /// <summary>A quick-use button whose currency icon no table names: a currency to apply, nothing more is shown.</summary>
        public static string QuickCurrencyUnnamed => T("Currency", "Moneda");

        /// <summary>The chat panel shown, with its hint ("Hold LT to chat").</summary>
        public static string ChatShown(string hint) => T($"Chat. {hint}", $"Chat. {hint}");

        public static string ChatHidden => T("Chat hidden", "Chat oculto");

        /// <summary>The chat channel chosen in its list (the game's own channel name).</summary>
        public static string ChatChannel(string name) => T($"Channel: {name}", $"Canal: {name}");

        /// <summary>The large map over the world shown, with its hint ("Hold D-pad down to interact with the map").</summary>
        public static string MapShown(string hint) => hint.Length == 0 ? T("Map", "Mapa") : T($"Map. {hint}", $"Mapa. {hint}");

        public static string MapHidden => T("Map hidden", "Mapa oculto");

        /// <summary>The eight sides a map hint can go, by <see cref="Services.StickDirection"/> octant: "sigue a la derecha".</summary>
        public static string[] HintSides => new[]
        {
            T("to the right", "a la derecha"), T("up right", "arriba a la derecha"), T("up", "arriba"), T("up left", "arriba a la izquierda"),
            T("to the left", "a la izquierda"), T("down left", "abajo a la izquierda"), T("down", "abajo"), T("down right", "abajo a la derecha"),
        };

        /// <summary>A line and the side it goes, when known: "Letrero: Pueblo de Ogham, a la derecha".</summary>
        public static string WithSide(string line, string side) => side.Length > 0 ? $"{line}, {side}" : line;

        /// <summary>A cue GGG placed on the map, as its look tells where it goes (<see cref="Services.MapHintRow.Hint"/>); side empty when not known.</summary>
        public static string MapHint(string hint, string side) => MapHint(hint, side, string.Empty);

        /// <summary>
        ///     A cue with the way its drawn pointer goes on screen when its model has one (the spears' raised ends, the bull's
        ///     footprints): what a sighted player sees, said before the mod's own walk to the goal.
        /// </summary>
        public static string MapHint(string hint, string side, string drawn) => (hint, side.Length > 0, drawn.Length > 0) switch
        {
            ("spears", true, true) => T($"Spears stuck in the ground, pointing {drawn}; the boss is {side}", $"Lanzas clavadas en el suelo, apuntan {drawn}; el jefe sigue {side}"),
            ("spears", false, true) => T($"Spears stuck in the ground, pointing {drawn}", $"Lanzas clavadas en el suelo, apuntan {drawn}"),
            ("cattle", true, true) => T($"Dead cattle, footprints lead {drawn}; the boss is {side}", $"Reses muertas, las huellas van {drawn}; el jefe sigue {side}"),
            ("cattle", false, true) => T($"Dead cattle, footprints lead {drawn}", $"Reses muertas, las huellas van {drawn}"),
            _ => MapHintAlone(hint, side),
        };

        private static string MapHintAlone(string hint, string side) => (hint, side.Length > 0) switch
        {
            ("cattle", true) => T($"Dead cattle, the blood trail goes {side}", $"Reses muertas, el rastro de sangre sigue {side}"),
            ("cattle", false) => T("Dead cattle", "Reses muertas"),
            ("mushrooms", true) => T($"Mushrooms, thicker {side}", $"Setas, más espesas {side}"),
            ("mushrooms", false) => T("Mushrooms", "Setas"),
            ("roots", true) => T($"Glowing roots, running {side}", $"Raíces luminosas, siguen {side}"),
            ("roots", false) => T("Glowing roots", "Raíces luminosas"),
            ("camp", _) => T("Explorer camp", "Campamento de exploradores"),
            ("snakes", _) => T("Slithering snakes", "Serpientes reptando"),
            ("serpentmark", true) => T($"The Serpent Clan's mark, their way goes {side}", $"Marca del clan de la serpiente, su camino sigue {side}"),
            ("serpentmark", false) => T("The Serpent Clan's mark", "Marca del clan de la serpiente"),
            ("spears", true) => T($"Spears stuck in the ground, the boss is {side}", $"Lanzas clavadas en el suelo, el jefe sigue {side}"),
            ("spears", false) => T("Spears stuck in the ground", "Lanzas clavadas en el suelo"),
            ("wheel", true) => T($"Four-way crossroad, the boss is {side}", $"Cruce de cuatro caminos, el jefe sigue {side}"),
            ("wheel", false) => T("Four-way crossroad", "Cruce de cuatro caminos"),
            ("lights", true) => T($"Lit hanging lamps, the exit is {side}", $"Lámparas colgantes encendidas, la salida sigue {side}"),
            ("lights", false) => T("Lit hanging lamps", "Lámparas colgantes encendidas"),
            ("hanged", _) => T("Bodies hanging from a tree", "Cuerpos colgados de un árbol"),
            ("crowbell", true) => T($"Hanging bells and animal bones: the narrow way to the Crowbell, {side}", $"Campanas colgadas y huesos de animales: el paso estrecho al Crowbell, {side}"),
            ("crowbell", false) => T("Hanging bells and animal bones: the narrow way to the Crowbell", "Campanas colgadas y huesos de animales: el paso estrecho al Crowbell"),
            ("unacarts", true) => T($"Broken carts by a hut: Una's home is {side}", $"Carros rotos junto a una cabaña: la casa de Una sigue {side}"),
            ("unacarts", false) => T("Broken carts by a hut: Una's home", "Carros rotos junto a una cabaña: la casa de Una"),
            ("ruinfloor", true) => T($"Paved ruins: the way out is near, {side}", $"Ruinas empedradas: la salida está cerca, {side}"),
            ("ruinfloor", false) => T("Paved ruins: the way out is near", "Ruinas empedradas: la salida está cerca"),
            ("potsdoor", _) => T("Clay pots stacked by a great door: the boss is behind it", "Vasijas apiladas junto a una gran puerta: el jefe está detrás"),
            ("bonearch", true) => T($"Bone arch, the boss is {side}", $"Arco de huesos, el jefe sigue {side}"),
            ("bonearch", false) => T("Bone arch", "Arco de huesos"),
            ("bile", _) => T("Green bile on the floor: two strong monsters guard this place", "Bilis verde en el suelo: dos monstruos fuertes guardan este lugar"),
            ("orokcamp", _) => T("Leafy huts: the Orok camp", "Chozas de hojas: el campamento orok"),
            ("kopecrift", _) => T("A rift in the floor: the stairs up are beside it", "Una grieta en el suelo: la escalera de subida está al lado"),
            _ => hint,
        };

        /// <summary>
        ///     A cue's short name as the end of a way ("hacia Raíles de la mina", "hacia Carros rotos junto a una cabaña"): a trail's
        ///     noun, a place's line up to its colon.
        /// </summary>
        public static string CueName(string hint, bool line)
        {
            var text = line ? TrailNoun(hint) : MapHint(hint, string.Empty, string.Empty);
            var colon = text.IndexOf(':');
            return colon > 0 ? text[..colon] : text;
        }

        /// <summary>What a trail is, by its row's hint.</summary>
        private static string TrailNoun(string hint) => hint switch
        {
            "river" => T("River", "Río"),
            "road" => T("Road", "Camino"),
            "street" => T("Paved street", "Calle empedrada"),
            "burrow" => T("Burrower's trail", "Rastro del excavador"),
            "cracks" => T("Cracks in the ground", "Grietas en el suelo"),
            "seals" => T("Maraketh seals on the walls", "Sellos maraketh en las paredes"),
            "snakes" => T("Slithering snakes", "Serpientes reptando"),
            "flames" => T("Burning effigy's flames", "Llamas de la efigie ardiendo"),
            "channel" => T("Gold channel", "Canal de oro"),
            "coast" => T("Coast", "Costa"),
            "cliff" => T("Cliff by the sea", "Acantilado junto al mar"),
            "swarm" => T("Locust swarm", "Enjambre de langostas"),
            "wayfinder" => T("Signal seal's guide", "Guía del sello"),
            "tracks" => T("Dreadnought's tracks", "Huellas del acorazado"),
            "ice" => T("Frozen river", "Río helado"),
            "powerline" => T("Power line", "Línea de energía"),
            "sacrifice" => T("Trail of blood", "Rastro de sangre"),
            "pillars" => T("Pillar bases", "Bases de pilares"),
            "rails" => T("Mine rails", "Raíles de la mina"),
            "chasm" => T("Chasm", "Abismo"),
            _ => hint,
        };

        /// <summary>A trail where the player stands on it: "River, half way, toward The Red Vale".</summary>
        public static string TrailAt(string hint, Services.TrailPart? part, string goal)
        {
            var noun = TrailNoun(hint);
            return part switch
            {
                Services.TrailPart.Start => T($"{noun}, at its beginning, toward {goal}", $"{noun}, al principio, hacia {goal}"),
                Services.TrailPart.Middle => T($"{noun}, half way, toward {goal}", $"{noun}, a mitad, hacia {goal}"),
                Services.TrailPart.End => T($"{noun}, near its end, toward {goal}", $"{noun}, cerca del final, hacia {goal}"),
                _ => T($"{noun}, toward {goal}", $"{noun}, hacia {goal}"),
            };
        }

        /// <summary>A trail in the scanner.</summary>
        public static string Trail(string hint, string goal)
        {
            var noun = TrailNoun(hint);
            return T($"Trail: {noun}, toward {goal}", $"Rastro: {noun}, hacia {goal}");
        }

        /// <summary>A signal seal still to use when the game's name for it is not known yet.</summary>
        public static string WayfinderName => T("Signal seal", "Sello de señalización");

        public static string TrailWrongWay(string line) => T($"Wrong way. {line}", $"Vas al revés. {line}");

        public static string TrailLeft(string hint, string side)
        {
            var noun = TrailNoun(hint);
            return side.Length > 0 ? T($"You leave the trail: {noun}, {side}", $"Dejas el rastro: {noun}, {side}") : T($"You leave the trail: {noun}", $"Dejas el rastro: {noun}");
        }

        public static string RitualAltarName => T("Ritual altar", "Altar de ritual");

        /// <summary>An NPC with the quest indicator over its head.</summary>
        public static string NpcWithQuest(string name) => T($"{name}, has a quest", $"{name}, con misión");

        public static string GoldPickedUp(long amount) => T($"Picked up {amount} gold", $"Recogido {amount} de oro");

        public static string PickedUp(string name, int added) => added > 0
            ? T($"Picked up {added} more: {name}", $"Recogido {added} más: {name}")
            : T($"Picked up: {name}", $"Recogido: {name}");

        /// <summary>The rarity word that ends a unique monster's scanner name ("El molinero hinchado, único").</summary>
        public static string UniqueRarityWord => RarityName(GameReader.RemoteEnums.Rarity.Unique);

        public static string RareRarityWord => RarityName(GameReader.RemoteEnums.Rarity.Rare);

        /// <summary>Enemies coming into view, biggest pack first: "Ahogado, 3, derecha. Lobo podrido, raro, arriba".</summary>
        public static string EnemiesAppeared(IEnumerable<(string Name, int Count, int Direction)> groups, bool directions = true) =>
            string.Join(". ", groups.Select(group =>
            {
                var named = group.Count > 1 ? $"{group.Name}, {group.Count}" : group.Name;
                return directions ? $"{named}, {StickDirections[group.Direction]}" : named;
            }));

        /// <summary>
        ///     The death screen read on its own: "Has muerto. resucitar en el punto de control"; hidden, it says so and that Y
        ///     (the game's hint "toggle death screen visibility [Y]") shows it.
        /// </summary>
        public static string DeathScreen(IReadOnlyList<string> texts, bool shown)
        {
            var read = texts.Count > 0 ? string.Join(". ", texts) : T("You have died", "Has muerto");
            return shown ? read : $"{read}. {DeathScreenHidden}";
        }

        /// <summary>A trade's other side with nothing on it.</summary>
        public static string Nothing => T("nothing", "nada");

        public static string DeathScreenHidden => T("The death screen is hidden: Y shows it", "La pantalla de muerte está oculta: Y la muestra");

        /// <summary>A place on a map by what it is beside: "cerca de Campamento de Sierraclara".</summary>
        public static string NearPlace(string name) => T($"near {name}", $"cerca de {name}");

        /// <summary>A straight-line distance in scanner steps: "a 35 pasos".</summary>
        public static string StepsAway(int steps) => T($"{Steps(steps)} away", $"a {Steps(steps)}");

        /// <summary>A first sighting: "Nueva salida: Sierraclara", "Nuevo punto de control", "Jefe a la vista: El molinero hinchado".</summary>
        public static string Discovered(Services.ScanEntry entry, string near = "") => entry.Kind switch
        {
            "checkpoint" when near.Length > 0 => T($"New checkpoint, {NearPlace(near)}", $"Nuevo punto de control, {NearPlace(near)}"),
            "checkpoint" => T("New checkpoint", "Nuevo punto de control"),
            "waypoint" => T($"New waypoint: {entry.Name}", $"Nuevo punto de ruta: {entry.Name}"),
            "portal" => T($"Portal: {entry.Name}", $"Portal: {entry.Name}"),
            Services.KeyPedestals.HeldKind => QuestPlace(entry.Name),
            _ when entry.Category == Services.ScanCategory.PointsOfInterest => T($"On the map: {entry.Name}", $"En el mapa: {entry.Name}"),
            _ when entry.Category == Services.ScanCategory.Enemies =>
                T($"Boss in sight: {entry.Name[..entry.Name.LastIndexOf(',')]}", $"Jefe a la vista: {entry.Name[..entry.Name.LastIndexOf(',')]}"),
            _ => T($"New exit: {entry.Name}", $"Nueva salida: {entry.Name}"),
        };

        /// <summary>
        ///     Requirements the character does not meet (drawn red), said after the item's name (D2R "cannot equip"):
        ///     "No puedes usarlo: Requiere Nivel 5".
        /// </summary>
        public static string Unmet(string requirements) => T($"Cannot use: {requirements}", $"No puedes usarlo: {requirements}");

        /// <summary>A named map piece or prop of the terrain files (catalog/places.json kinds).</summary>
        /// <summary>A piece come in sight: "Escaleras de bajada, arriba a la izquierda".</summary>
        public static string PlaceAhead(string kind, string side) => $"{PlaceName(kind)}, {side}";

        public static string PlaceName(string kind) => kind switch
        {
            "bridge" => T("bridge", "puente"),
            "stairs" => T("stairs", "escaleras"),
            "narrow" => T("narrow passage", "paso estrecho"),
            "stairs_down" => T("stairs down", "escaleras de bajada"),
            "stairs_up" => T("stairs up", "escaleras de subida"),
            "door" => T("door", "puerta"),
            "gate" => T("gate", "portón"),
            "ruins" => T("ruins", "ruinas"),
            "church" => T("church", "iglesia"),
            "graveyard" => T("graveyard", "cementerio"),
            "hut" => T("hut", "cabaña"),
            "tower" => T("tower", "torre"),
            "temple" => T("temple", "templo"),
            "arena" => T("arena", "arena"),
            "entrance" => T("entrance", "entrada"),
            "dock" => T("dock", "muelle"),
            "waterfall" => T("waterfall", "cascada"),
            "encampment" => T("encampment", "campamento"),
            "courtyard" => T("courtyard", "patio"),
            "alley" => T("alley", "callejón"),
            "ramp" => T("ramp", "rampa"),
            "lake" => T("lake", "lago"),
            "corridor" => T("corridor", "pasillo"),
            "tomb" => T("tomb", "tumba"),
            "forge" => T("forge", "forja"),
            "statue" => T("statue", "estatua"),
            "well" => T("well", "pozo"),
            "boat" => T("boat", "barca"),
            "market" => T("market", "mercado"),
            "garden" => T("garden", "jardín"),
            "library" => T("library", "biblioteca"),
            "ballroom" => T("ballroom", "salón de baile"),
            "fireplace" => T("fireplace", "chimenea"),
            "window" => T("large window", "ventanal"),
            "organ" => T("organ", "órgano"),
            "hole" => T("hole", "agujero"),
            "walkway" => T("walkway", "pasarela"),
            "platform" => T("platform", "plataforma"),
            "chasm" => T("chasm", "abismo"),
            "pillar" => T("columns", "columnas"),
            "cell" => T("cell", "celda"),
            "oven" => T("oven", "horno"),
            "cart" => T("cart", "carro"),
            "campfire" => T("campfire", "fogata"),
            "anvil" => T("anvil", "yunque"),
            "noticeboard" => T("notice board", "tablón de anuncios"),
            "waterwheel" => T("water wheel", "rueda del molino"),
            "tent" => T("tent", "tienda de campaña"),
            "stall" => T("stall", "puesto"),
            "altar" => T("altar", "altar"),
            "fountain" => T("fountain", "fuente"),
            "throne" => T("throne", "trono"),
            "stump" => T("stump", "tocón"),
            "barrel" => T("barrel", "barril"),
            "crate" => T("crate", "caja"),
            "table" => T("table", "mesa"),
            "urn" => T("urn", "urna"),
            "corpse" => T("corpse", "cadáver"),
            "banner" => T("banner", "estandarte"),
            "cage" => T("cage", "jaula"),
            "bench" => T("bench", "banco"),
            "gallows" => T("gallows", "patíbulo"),
            "skeleton" => T("skeleton", "esqueleto"),
            "ladder" => T("ladder", "escalera de mano"),
            "deadtree" => T("dead trunk", "tronco seco"),
            "chair" => T("chair", "silla"),
            "bell" => T("bell", "campana"),
            "weaponrack" => T("weapon rack", "armero"),
            "fence" => T("fence", "valla"),
            "machine" => T("machine", "máquina"),
            "totem" => T("totem", "tótem"),
            "haystack" => T("hay bale", "fardo de heno"),
            "bed" => T("bed", "cama"),
            "bookshelf" => T("bookshelf", "estantería"),
            "cannon" => T("cannon", "cañón"),
            _ => kind,
        };

        /// <summary>A monster's modifiers after its name and rarity, in the game's words and order.</summary>
        public static string WithMods(string name, System.Collections.Generic.IReadOnlyList<string> mods) =>
            mods.Count == 0 ? name : $"{name}, {string.Join(", ", mods)}";

        /// <summary>The thing the right stick aims at: "Drowned", "Bloated Miller, unique, 40 percent".</summary>
        public static string Target(string name, int? lifePercent) => lifePercent is { } life and < 100
            ? T($"{name}, {life} percent", $"{name}, {life} por ciento")
            : name;
    }
}
