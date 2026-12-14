namespace Poe2Accessibility
{
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Services;

    /// <summary>Spoken strings of the league mechanics: their objects' names, progress, shrines, the fog, Expedition charges.</summary>
    public static partial class Announcements
    {
        // A Conquerors troop's tags, as the game's ConquerorsTroopTags names them in each language (TroopIcons).
        public static string TroopRanged => T("Ranged", "A distancia");
        public static string TroopMelee => T("Melee", "Cuerpo a cuerpo");
        public static string TroopBeast => T("Beast", "Bestia");
        public static string TroopUndead => T("Undead", "No muerto");
        public static string TroopHuman => T("Human", "Humano");
        public static string TroopLightweight => T("Lightweight", "Ligero");
        public static string TroopGargantuan => T("Gargantuan", "Gigante");

        // The damage a troop resists or is weak to (ConquerorsTroopResistances' pictures; its texts are English only).
        public static string TroopFire => T("fire", "el fuego");
        public static string TroopCold => T("cold", "el frío");
        public static string TroopLightning => T("lightning", "el rayo");
        public static string TroopPhysical => T("physical damage", "el daño físico");

        /// <summary>A troop's resistance picture: "Resiste el fuego".</summary>
        public static string TroopResists(string damage) => T($"Resists {damage}", $"Resiste {damage}");

        /// <summary>A troop's weakness picture (the red flame on the Ezomyte Cleaver's portrait): "Débil ante el fuego".</summary>
        public static string TroopWeakTo(string damage) => T($"Weak to {damage}", $"Débil ante {damage}");

        /// <summary>
        ///     A slot of the Conquerors' army grid by its row and its place in it: "fila delantera, 3 de 4". Row I is the front
        ///     (the axe silhouette, `conquerorsunitlocation` Front), row II the back (the bow); the enemy's grid is said with
        ///     "enemigo" first.
        /// </summary>
        public static string ArmyRowPlace(bool front, bool enemy, int index, int count)
        {
            var row = front ? T("front row", "fila delantera") : T("back row", "fila trasera");
            var place = T($"{row}, {index} of {count}", $"{row}, {index} de {count}");
            return enemy ? $"{T("enemy", "enemigo")}, {place}" : place;
        }

        /// <summary>A Conquerors troop picked up to be placed: "Llevas Hendidor ezomita, 7".</summary>
        public static string TroopHeld(string troop) => T($"Holding {troop}", $"Llevas {troop}");

        /// <summary>A troop of the battlefield's army panel already placed on the field (the panel's check).</summary>
        public static string TroopOnField => T("on the field", "en el campo");

        /// <summary>A place of the battlefield a troop can be put on.</summary>
        public static string BattlefieldPosition => T("Position", "Posición");

        /// <summary>A battlefield position a troop stands on.</summary>
        public static string PositionTaken => T("with a troop", "con tropa");

        /// <summary>A battlefield position nothing stands on.</summary>
        public static string PositionFree => T("free", "libre");

        /// <summary>A battlefield position held by an enemy squad: A does nothing there.</summary>
        public static string PositionEnemy => T("enemy's", "del enemigo");

        /// <summary>The power placed on the battlefield, and the power the battle needs while it is short: "Poder en el campo: 24 de 42".</summary>
        public static string FieldPower(int placed, int? required) => required is { } needed
            ? T($"Power on the field: {placed} of {needed}", $"Poder en el campo: {placed} de {needed}")
            : T($"Power on the field: {placed}", $"Poder en el campo: {placed}");

        /// <summary>
        ///     The power placed once it is enough, with why the battle still cannot start (the start button's own words) or that it
        ///     can: "Poder en el campo: 852 de 261, suficiente. Listo: iniciar batalla, RB". An empty refusal (the button not read)
        ///     says neither.
        /// </summary>
        public static string FieldPowerEnough(int placed, int? required, string? refusal) => Sentences(new[]
        {
            required is { } needed
                ? T($"Power on the field: {placed} of {needed}, enough", $"Poder en el campo: {placed} de {needed}, suficiente")
                : FieldPower(placed, null),
            refusal ?? T($"Ready: start the battle, {ButtonName("ShoulderButtonRight", false)}", $"Listo: iniciar batalla, {ButtonName("ShoulderButtonRight", false)}"),
        });

        /// <summary>The enemy army's power on the battlefield: "Poder del enemigo: 409".</summary>
        public static string EnemyPower(int power) => T($"Enemy power: {power}", $"Poder del enemigo: {power}");

        /// <summary>A battlefield position by its row and lane, the enemy's marked: "Fila delantera, carril 1 de 4".</summary>
        public static string BattlePlace(bool front, bool enemy, int lane, int lanes)
        {
            var place = front ? T($"front row, lane {lane} of {lanes}", $"fila delantera, carril {lane} de {lanes}")
                : T($"back row, lane {lane} of {lanes}", $"fila trasera, carril {lane} de {lanes}");
            return Capitalised(enemy ? $"{T("enemy", "enemigo")}, {place}" : place);
        }

        /// <summary>The player's back-row position only the siege weapon can take.</summary>
        public static string SiegeWeaponPlace => T("siege weapon slot", "hueco del arma de asedio");

        /// <summary>The siege weapon stands on its position (the army panel's item is checked).</summary>
        public static string SiegeWeaponOn => T("the siege weapon is on it", "con el arma de asedio");

        /// <summary>The siege weapon's position is empty.</summary>
        public static string SiegeWeaponOff => T("no siege weapon on it", "sin el arma de asedio");

        /// <summary>The enemy squads of a position's lane, front first: "frente a Lancera faridun, 15 y Lanzadora de jabalina faridun, 7".</summary>
        public static string Facing(IReadOnlyList<string> squads) => T($"Facing {And(squads)}", $"Frente a {And(squads)}");

        /// <summary>The player's other troops in the lane of the position a troop is held over: "Junto a Taumaturgo de hierro, 15".</summary>
        public static string LaneMates(IReadOnlyList<string> troops) => T($"Beside {And(troops)}", $"Junto a {And(troops)}");

        /// <summary>What favours the troop held in a lane: "Ventaja: haces 100% más daño a Lancera faridun".</summary>
        public static string BattleAdvantage(string effects) => T($"Advantage: {effects}", $"Ventaja: {effects}");

        /// <summary>What goes against the troop held in a lane.</summary>
        public static string BattleDisadvantage(string effects) => T($"Disadvantage: {effects}", $"Desventaja: {effects}");

        /// <summary>The troop held deals more or less damage to these squads: "haces 100% más daño a Lancera faridun".</summary>
        public static string YouDeal(int percent, bool more, string squads) => more
            ? T($"you deal {percent}% more damage to {squads}", $"haces {percent}% más daño a {squads}")
            : T($"you deal {percent}% less damage to {squads}", $"haces {percent}% menos daño a {squads}");

        /// <summary>The troop held takes more or less damage from these squads: "recibes 75% menos daño de Lanzadora de jabalina faridun".</summary>
        public static string YouTake(int percent, bool more, string squads) => more
            ? T($"you take {percent}% more damage from {squads}", $"recibes {percent}% más daño de {squads}")
            : T($"you take {percent}% less damage from {squads}", $"recibes {percent}% menos daño de {squads}");

        /// <summary>"A", "A y B", "A, B y C".</summary>
        public static string And(IReadOnlyList<string> items) =>
            items.Count <= 1 ? string.Concat(items) : string.Join(", ", items.Take(items.Count - 1)) + T(" and ", " y ") + items[^1];

        /// <summary>The Breach's bar under the HUD: "Fisura al 45 por ciento, 12 segundos".</summary>
        public static string BreachBar(int percent, int? seconds) => seconds is { } left
            ? T($"Breach at {percent} percent, {left} seconds", $"Fisura al {percent} por ciento, {left} segundos")
            : T($"Breach at {percent} percent", $"Fisura al {percent} por ciento");

        /// <summary>The Delirium's bar under the HUD: how far its front has gone, as the bar writes it.</summary>
        public static string DeliriumBar(int percent) => T($"Delirium at {percent} percent", $"Delirio al {percent} por ciento");

        /// <summary>The marks still ahead on the Delirium's bar: "Próxima recompensa al 60 por ciento, 3 por delante".</summary>
        public static string DeliriumMarks(int nextPercent, int ahead) => ahead == 1
            ? T($"Next reward at {nextPercent} percent", $"Próxima recompensa al {nextPercent} por ciento")
            : T($"Next reward at {nextPercent} percent, {ahead} ahead", $"Próxima recompensa al {nextPercent} por ciento, {ahead} por delante");

        /// <summary>The scanner's name of a league object the game shows none for; a marker by what it would dig up.</summary>
        public static string LeaguePieceName(LeaguePiece piece, ExpeditionFind? find) => piece switch
        {
            LeaguePiece.VerisiumRemnant => T("Verisium Remnant", "Remanente de verisium"),
            LeaguePiece.ExpeditionMarker => find switch
            {
                ExpeditionFind.Chest => T("Expedition chest", "Cofre de expedición"),
                ExpeditionFind.Elite => T("Expedition elite", "Élite de expedición"),
                ExpeditionFind.Monsters => T("Expedition monsters", "Monstruos de expedición"),
                ExpeditionFind.SpecialMonsters => T("Expedition special monsters", "Monstruos especiales de expedición"),
                ExpeditionFind.Boss => T("Expedition boss", "Jefe de expedición"),
                _ => T("Expedition marker", "Marcador de expedición"),
            },
            LeaguePiece.ExpeditionRelic => T("Expedition relic", "Reliquia de expedición"),
            LeaguePiece.ExpeditionBlastObject => T("Explosive object: blows with the charges", "Objeto explosivo: estalla con las cargas"),
            LeaguePiece.ShardBoss => T("Delirium shard: boss", "Fragmento de delirio: jefe"),
            LeaguePiece.ShardMirroredBoss => T("Delirium shard: mirrored boss", "Fragmento de delirio: jefe reflejado"),
            LeaguePiece.ShardPortal => T("Delirium shard: portal", "Fragmento de delirio: portal"),
            LeaguePiece.ShardElites => T("Delirium shard: elites", "Fragmento de delirio: élites"),
            LeaguePiece.ShardPauseFog => T("Delirium shard: pauses the fog", "Fragmento de delirio: pausa la niebla"),
            LeaguePiece.ShardRareMods => T("Delirium shard: Delirium modifiers on rares", "Fragmento de delirio: modificadores de delirio en los raros"),
            LeaguePiece.ShardGrandMirror => T("Delirium shard: Grand Mirror", "Fragmento de delirio: Espejo grande"),
            LeaguePiece.GrandMirror => T("Grand Mirror", "Espejo grande"),
            LeaguePiece.AzmeriSpirit => T("Azmeri spirit", "Espíritu azmeri"),
            LeaguePiece.BreachSkill => T("Breach skill", "Habilidad de fisura"),
            LeaguePiece.AbyssCrack => T("Abyss fissure", "Grieta del abismo"),
            _ => string.Empty,
        };

        /// <summary>An Expedition find the charges already placed will blow.</summary>
        public static string ExpeditionCovered(string find) => T($"{find}, covered", $"{find}, cubierto");

        /// <summary>A league object's news; <paramref name="name"/> is the game's name of a strongbox or an exile, <paramref name="wave"/> the Simulacrum's from 1.</summary>
        public static string League(LeagueLine line, string name, int wave) => line switch
        {
            LeagueLine.RemnantTome => T("Verisium Remnant: open the Runeshape Tome", "Remanente de verisium: abre el Tomo de runas"),
            LeagueLine.RemnantWaves => T("Verisium Remnant: waves of monsters", "Remanente de verisium: oleadas de monstruos"),
            LeagueLine.RemnantReward => T("Verisium Remnant: reward ready, shatter it", "Remanente de verisium: recompensa lista, rómpelo"),
            LeagueLine.RemnantSpoiled => T("Verisium Remnant spoiled", "Remanente de verisium estropeado"),
            LeagueLine.DetonatorReady => T("Detonator Ready", "Detonador listo"),
            LeagueLine.Detonated => T("Explosives Detonated", "Explosivos detonados"),
            LeagueLine.DeliriumBegan => T("Delirium Mirror activated: stay inside the fog", "Espejo de delirio activado: quédate dentro de la niebla"),
            LeagueLine.InFog => T("In the fog", "En la niebla"),
            LeagueLine.OutOfFog => T("Out of the fog", "Fuera de la niebla"),
            LeagueLine.SimulacrumWave => T($"Wave {wave} of {LeaguePieces.SimulacrumWaves}", $"Oleada {wave} de {LeaguePieces.SimulacrumWaves}"),
            LeagueLine.SimulacrumWaveCleared => T("Wave cleared; the next starts at the mirror", "Oleada superada; la siguiente empieza en el espejo"),
            LeagueLine.SimulacrumOver => T("Simulacrum over", "Simulacro terminado"),
            LeagueLine.BreachOpen => T("Breach open", "Fisura abierta"),
            LeagueLine.BreachStabilised => T("Breach Stabilised: stronger monsters from the centre", "Fisura estabilizada: monstruos más fuertes desde el centro"),
            LeagueLine.StableBreachCollapsed => T("Stable Breach Collapsed", "Fisura estable colapsada"),
            LeagueLine.UnstableBreachCollapsed => T("Unstable Breach Collapsed", "Fisura inestable colapsada"),
            LeagueLine.StrongboxAmbush => T($"{StrongboxName(name)}: ambush", $"{StrongboxName(name)}: emboscada"),
            LeagueLine.StrongboxReady => T($"{StrongboxName(name)}: can be opened", $"{StrongboxName(name)}: ya se puede abrir"),
            LeagueLine.RogueExileFight => name.Length > 0 ? T($"{name}, rogue exile", $"{name}, exiliado renegado") : T("Rogue exile", "Exiliado renegado"),
            LeagueLine.BeaconReady => T("Vaal Beacon ready", "Foco vaal listo"),
            LeagueLine.BeaconDone => T("Vaal Beacon complete", "Foco vaal completado"),
            LeagueLine.BeaconPortal => T("Portal to the Vaal Ruins open", "Portal a las Ruinas vaal abierto"),
            LeagueLine.RitualDone => T("Ritual complete", "Ritual completado"),
            LeagueLine.RitualReady => T("Ritual altar ready: use it to revive the monsters and begin", "Altar de ritual listo: úsalo para revivir a los monstruos y empezar"),
            LeagueLine.AbyssOpens => T("The Abyss pit opens: monsters", "El foso del abismo se abre: monstruos"),
            LeagueLine.EssenceCracked => T("Essence cracked", "Esencia agrietada"),
            LeagueLine.EssenceCrackedMore => T("Essence cracked further", "Esencia más agrietada"),
            LeagueLine.EssenceFreed => T("Essence freed: the monster attacks", "Esencia liberada: el monstruo ataca"),
            _ => T("Abyss closed", "Abismo cerrado"),
        };

        /// <summary>What the client's rulesets tell: a Breach's ring by quarters and its edge crossed, the Trial of Chaos' round.</summary>
        public static string Ruleset(RulesetLine line) => line switch
        {
            RulesetLine.BreachQuarter => T("Breach a quarter grown", "Fisura a un cuarto"),
            RulesetLine.BreachHalf => T("Breach half grown", "Fisura a la mitad"),
            RulesetLine.BreachThreeQuarters => T("Breach three quarters grown", "Fisura a tres cuartos"),
            RulesetLine.OutsideBreach => T("Outside the Breach's ring", "Fuera del anillo de la fisura"),
            RulesetLine.BreachClosing => T("The Breach closes in 10 seconds", "La fisura se cierra en 10 segundos"),
            _ => T("Inside the Breach's ring", "Dentro del anillo de la fisura"),
        };

        /// <summary>
        ///     The Delirium fog's edges; <paramref name="side"/> is where to go on the screen ("arriba a la derecha"), empty when the
        ///     ground does not tell.
        /// </summary>
        public static string Fog(FogLine line, string side) => (line, side.Length > 0) switch
        {
            (FogLine.LeftBehind, true) => T($"The fog has left you behind: it went {side}", $"La niebla te dejó atrás: se fue {side}"),
            (FogLine.LeftBehind, false) => T("The fog has left you behind", "La niebla te dejó atrás"),
            (FogLine.Outran, true) => T($"You are ahead of the fog: go back {side}", $"Vas por delante de la niebla: vuelve {side}"),
            (FogLine.Outran, false) => T("You are ahead of the fog: wait for it", "Vas por delante de la niebla: espérala"),
            (FogLine.RearNear, true) => T($"The fog is fading behind you: move on {side}", $"La niebla se disipa detrás de ti: avanza {side}"),
            (FogLine.RearNear, false) => T("The fog is fading behind you: move on", "La niebla se disipa detrás de ti: avanza"),
            _ => T("You are at the fog's front edge: slow down", "Estás en el borde delantero de la niebla: frena"),
        };

        /// <summary>The Trial of Chaos' bar by quarters, under the game's own name of it (ClientStrings UltimatumBarDisplayName).</summary>
        public static string TrialProgress(int percent) => T($"Challenge Progress: {percent}%", $"Progreso del desafío: {percent} %");

        /// <summary>A monster an Azmeri spirit has reached, by the game's name of it and of the buff.</summary>
        public static string Possessed(string name) => name.Length > 0
            ? T($"{name}, Possessed by an Azmeri Spirit", $"{name}, poseído por un espíritu azmeri")
            : T("A monster is Possessed by an Azmeri Spirit", "Un monstruo está poseído por un espíritu azmeri");

        /// <summary>The shrine just used, by its name and what its buff says (Shrines and BuffDefinitions).</summary>
        public static string Shrine(ShrineKind shrine) => shrine switch
        {
            ShrineKind.Meteoric => T(
                "Meteoric Shrine. You gain Damage as Fire Damage and Meteors rain down around you.",
                "Santuario de meteoritos. Ganas el daño como daño de fuego y caen meteoritos a tu alrededor."),
            ShrineKind.Tempest => T(
                "Tempest Shrine. You gain Damage as Lightning Damage and bolts strike the ground around you.",
                "Santuario de tempestad. Ganas el daño como daño de rayo y unas descargas golpean el suelo a tu alrededor."),
            ShrineKind.Freezing => T(
                "Freezing Shrine. You gain Damage as Cold Damage and freezing shards fire around you in a spiral.",
                "Santuario de congelamiento. Ganas el daño como daño de hielo y unas esquirlas congelantes se disparan a tu alrededor en forma de espiral."),
            ShrineKind.Gloom => T(
                "Gloom Shrine. You gain Damage as Chaos Damage and slain enemies can explode dealing Chaos Damage based on their maximum Life.",
                "Santuario de penumbra. Ganas el daño como daño de caos, y los enemigos derrotados pueden explotar para infligir daño de caos en función de su vida máxima."),
            ShrineKind.Acceleration => T(
                "Acceleration Shrine. You have increased Skill and Movement Speed.",
                "Santuario de aceleración. Tienes las velocidades de habilidades y movimiento aumentadas."),
            ShrineKind.Divine => T("Divine Shrine. You cannot be Damaged.", "Santuario divino. No te pueden infligir daño."),
            ShrineKind.Seeking => T(
                "Seeking Shrine. You have increased Rarity of Items Found.",
                "Santuario de búsqueda. Tienes rareza de objetos encontrados aumentada."),
            ShrineKind.Enduring => T("Enduring Shrine. You have increased Life and Defences.", "Santuario de fortaleza. Tienes vida y defensas aumentadas."),
            ShrineKind.Replenishing => T("Replenishing Shrine. You are regenerating Life and Mana.", "Santuario de recarga. Regeneras vida y maná."),
            ShrineKind.Enlightening => T("Enlightening Shrine. You gain increased Experience.", "Santuario de instrucción. Ganas experiencia aumentada."),
            ShrineKind.Greed => T("Greed Shrine. Monsters you kill only drop gold.", "Santuario de avaricia. Los monstruos que matas solo arrojan oro."),
            ShrineKind.Resistance => T(
                "Resistance Shrine. You have additional Resistance to Elemental Damage.",
                "Santuario de resistencia. Tienes resistencia adicional al daño elemental."),
            ShrineKind.Diamond => T("Diamond Shrine. You always deal Critical Hits.", "Santuario de diamante. Siempre infliges impactos críticos."),
            ShrineKind.Corrupting => T("Corrupting Shrine. All item drops are Corrupted.", "Santuario corruptor. Todos los objetos que caen están corruptos."),
            _ => T(
                "Greed Shrine. All Equipment found converted to other items.",
                "Santuario de avaricia. Todo el equipamiento que cae se convierte en otros objetos."),
        };

        /// <summary>
        ///     The lesser shrine just used: the game's name of it and what its buff does (BuffDefinitions' stats: Shrines rows 24-29,
        ///     20 seconds each). A buff of none of the six says the name alone.
        /// </summary>
        public static string LesserShrine(string name, string buff)
        {
            var effect = buff switch
            {
                "shrine_acceleration" => T("You act faster and your projectiles fly faster.", "Actúas más rápido y tus proyectiles vuelan más rápido."),
                "shrine_brutal" => T(
                    "You deal more damage, knock enemies back and stun them for longer.",
                    "Infliges más daño, empujas a los enemigos y los aturdes durante más tiempo."),
                "shrine_regen" => T("You are regenerating Life and Mana.", "Regeneras vida y maná."),
                "shrine_massive" => T(
                    "You are larger, with more Area of Effect and maximum Life.",
                    "Eres más grande, con más área de efecto y vida máxima."),
                "shrine_resistance" => T("You have additional Resistance to Elemental Damage.", "Tienes resistencia adicional al daño elemental."),
                "shrine_defence" => T("You have more Armour, Evasion and Energy Shield.", "Tienes más armadura, evasión y escudo de energía."),

                // Romira's shrines of 1.0, after BuffDefinitions' own words.
                "shrine_vampire_corrupted_blood_player" => T("You are applying Corrupted Blood to enemies.", "Aplicas sangre corrupta a los enemigos."),
                "shrine_vampire_beyond_player" => T("Enemies you kill attract the Sanguar.", "Los enemigos que matas atraen al Sanguar."),
                "shrine_vampire_bleed" => T("All your hits inflict a stronger Bleeding.", "Todos tus impactos causan un sangrado más fuerte."),
                "shrine_vampire_cull" => T("You have Culling Strike.", "Tienes golpe de gracia."),
                "shrine_vampire_leech" => T("You Leech Life from all the damage you deal.", "Robas vida con todo el daño que infliges."),
                "shrine_vampire_corrupted_blood_opening_blow" => T(
                    "Your first blow on each enemy inflicts Corrupted Blood.",
                    "Tu primer golpe a cada enemigo causa sangre corrupta."),
                "shrine_vampire_souleater" => T("You may Eat the Souls of monsters you kill.", "Puedes devorar el alma de los monstruos que matas."),
                _ => string.Empty,
            };
            return name.Length == 0 ? effect : effect.Length == 0 ? name : $"{name}. {effect}";
        }

        /// <summary>An Expedition chest marker by what its model says it holds.</summary>
        public static string ExpeditionChestName(ExpeditionChest chest) => chest switch
        {
            ExpeditionChest.Armour => T("Expedition armour chest", "Cofre de armaduras de expedición"),
            ExpeditionChest.Currency => T("Expedition currency chest", "Cofre de objetos monetarios de expedición"),
            ExpeditionChest.Gems => T("Expedition gem chest", "Cofre de gemas de expedición"),
            ExpeditionChest.League => T("Expedition league chest", "Cofre de liga de expedición"),
            ExpeditionChest.Maps => T("Expedition map chest", "Cofre de mapas de expedición"),
            ExpeditionChest.Trinkets => T("Expedition jewellery chest", "Cofre de joyería de expedición"),
            ExpeditionChest.Uniques => T("Expedition unique chest", "Cofre de únicos de expedición"),
            ExpeditionChest.Weapons => T("Expedition weapon chest", "Cofre de armas de expedición"),
            ExpeditionChest.Treasure => T("Expedition treasure chest", "Cofre del tesoro de expedición"),
            _ => LeaguePieceName(LeaguePiece.ExpeditionMarker, ExpeditionFind.Chest),
        };

        /// <summary>Expedition placement mode began or ended (the game shows it only by its legend).</summary>
        public static string PlacementModeOn => T("Placing explosives", "Colocando explosivos");

        public static string PlacementModeOff => T("Out of placement mode", "Fuera del modo de colocación");

        /// <summary>Every charge is placed and a Verisium Remnant is still out of reach: its recipe will not run.</summary>
        public static string RemnantLeftOut => T("The Verisium Remnant is not covered: its recipe will be lost", "El remanente de verisium no está cubierto: su receta se perderá");

        /// <summary>A find's name, as the scanner lists it.</summary>
        public static string FindName(ExpeditionFind find) => find switch
        {
            ExpeditionFind.Remnant => LeaguePieceName(LeaguePiece.VerisiumRemnant, null),
            ExpeditionFind.Relic => LeaguePieceName(LeaguePiece.ExpeditionRelic, null),
            ExpeditionFind.BlastObject => T("Explosive object", "Objeto explosivo"),
            _ => LeaguePieceName(LeaguePiece.ExpeditionMarker, find),
        };

        /// <summary>While placing a charge: the nearest find it would not blow, from the charge ("Next: Expedition chest, 6 steps, up left").</summary>
        public static string ExplosiveNextFind(string find, int steps, string direction, bool fromCharge) =>
            fromCharge
                ? steps < 1 ? T($"From the charge, left: {find}, here", $"Desde la carga, sin cubrir: {find}, aquí") : T($"From the charge, left: {find}, {Steps(steps)}, {direction}", $"Desde la carga, sin cubrir: {find}, {Steps(steps)}, {direction}")
                : steps < 1 ? T($"Nearest left from you: {find}, here", $"Más cerca de ti sin cubrir: {find}, aquí") : T($"Nearest left from you: {find}, {Steps(steps)}, {direction}", $"Más cerca de ti sin cubrir: {find}, {Steps(steps)}, {direction}");

        /// <summary>"Covers 2 chests, 1 elite": what the Expedition charge being placed would blow.</summary>
        public static string ExpeditionCovers(IReadOnlyList<(ExpeditionFind Find, int Count)> finds)
        {
            if (finds.Count == 0)
            {
                return T("Covers nothing", "No cubre nada");
            }

            var list = string.Join(", ", finds.Select(find => FindCount(find.Find, find.Count)));
            return T($"Covers {list}", $"Cubre {list}");
        }

        /// <summary>The Expedition charge being placed cannot go where it stands.</summary>
        public static string ExplosiveRefused => T("Cannot be placed here", "No se puede colocar aquí");

        /// <summary>The charge back within reach of the chain after the game's "Out of range": set there, it joins the chain.</summary>
        public static string ExplosiveInReach => T("In reach", "Al alcance");

        /// <summary>The charge on a place it can go again after one it refused.</summary>
        public static string ExplosiveAllowed => T("Can be placed here", "Se puede colocar aquí");

        /// <summary>
        ///     The HUD's count of the charges set ("Explosives Placed: {0}/{1}"), without the most it does not tell us; with how many
        ///     finds no charge reaches yet, when that is read.
        /// </summary>
        public static string ExplosivesPlaced(int count, int? total, IReadOnlyList<(ExpeditionFind Find, int Count)>? uncovered)
        {
            // "Explosives Placed: {0}/{1}" is the game's own line (ClientStrings SideEncounterExpeditionPlacedCount).
            var placed = total is { } most ? T($"Explosives Placed: {count}/{most}", $"Explosivos colocados: {count}/{most}") : T($"Explosives Placed: {count}", $"Explosivos colocados: {count}");
            var left = FindsUncovered(uncovered);
            return left.Length == 0 ? placed : $"{placed}; {left}";
        }

        /// <summary>
        ///     What no Expedition charge placed reaches yet, by kind ("Not covered: 1 remnant, 2 chests, 30 monsters"), said after the
        ///     game's own count; empty when that is not read.
        /// </summary>
        public static string FindsUncovered(IReadOnlyList<(ExpeditionFind Find, int Count)>? uncovered)
        {
            if (uncovered is null)
            {
                return string.Empty;
            }

            if (uncovered.Count == 0)
            {
                return T("Every find covered", "Todo cubierto");
            }

            var list = string.Join(", ", uncovered.Select(find => FindCount(find.Find, find.Count)));
            return T($"Not covered: {list}", $"Sin cubrir: {list}");
        }

        private static string StrongboxName(string name) => name.Length > 0 ? name : T("Strongbox", "Caja fuerte");

        private static string FindCount(ExpeditionFind find, int count) => (find, count == 1) switch
        {
            (ExpeditionFind.Chest, true) => T("1 chest", "1 cofre"),
            (ExpeditionFind.Chest, false) => T($"{count} chests", $"{count} cofres"),
            (ExpeditionFind.Elite, true) => T("1 elite", "1 élite"),
            (ExpeditionFind.Elite, false) => T($"{count} elites", $"{count} élites"),
            (ExpeditionFind.Monsters, true) => T("1 monster", "1 monstruo"),
            (ExpeditionFind.Monsters, false) => T($"{count} monsters", $"{count} monstruos"),
            (ExpeditionFind.SpecialMonsters, true) => T("1 special monster", "1 monstruo especial"),
            (ExpeditionFind.SpecialMonsters, false) => T($"{count} special monsters", $"{count} monstruos especiales"),
            (ExpeditionFind.Boss, true) => T("1 boss", "1 jefe"),
            (ExpeditionFind.Boss, false) => T($"{count} bosses", $"{count} jefes"),
            (ExpeditionFind.BlastObject, true) => T("1 explosive object", "1 objeto explosivo"),
            (ExpeditionFind.BlastObject, false) => T($"{count} explosive objects", $"{count} objetos explosivos"),
            (ExpeditionFind.Relic, true) => T("1 relic", "1 reliquia"),
            (ExpeditionFind.Relic, false) => T($"{count} relics", $"{count} reliquias"),
            (_, true) => T("1 remnant", "1 remanente"),
            _ => T($"{count} remnants", $"{count} remanentes"),
        };
    }
}
