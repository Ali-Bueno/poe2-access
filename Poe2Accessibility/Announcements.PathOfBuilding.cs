namespace Poe2Accessibility
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Poe2Accessibility.Services;

    /// <summary>Spoken strings of the Path of Building calculations (Services/PathOfBuilding).</summary>
    public static partial class Announcements
    {
        public static string PoBCalculating => T("Calculating with Path of Building", "Calculando con Path of Building");

        public static string PoBBusy => T("Path of Building is still calculating", "Path of Building aún está calculando");

        public static string PoBMissing => T(
            "Path of Building is not installed. Hold the mod button for the settings menu: under Path of Building, Download gets it",
            "Path of Building no está instalado. Mantén el botón del mod para el menú de ajustes: en Path of Building, Descargar lo trae");

        public static string PoBHelperMissing => T("The mod's Path of Building helper is missing. Reinstall the mod", "Falta el ayudante de Path of Building del mod. Reinstala el mod");

        public static string PoBNoCharacter => T(
            "Open the passive tree once first, so the mod knows your passives",
            "Abre antes el árbol de pasivas una vez, para que el mod conozca tus pasivas");

        public static string PoBNothingToTry => T("Nothing to try here: focus an item that can be worn, or a passive", "Nada que probar aquí: enfoca un objeto que se pueda equipar, o una pasiva");

        public static string PoBNoWay => T("No way to that passive from your tree", "No hay camino a esa pasiva desde tu árbol");

        public static string PoBFailed(string why) => T($"Path of Building could not calculate: {why}", $"Path of Building no pudo calcular: {why}");

        public static string PoBDownloading => T(
            "Downloading Path of Building, about 400 megabytes. It takes a minute or two; you can keep playing",
            "Descargando Path of Building, unos 400 megabytes. Tarda un minuto o dos; puedes seguir jugando");

        public static string PoBDownloaded(string tag) => T($"Path of Building {tag} is ready", $"Path of Building {tag} está listo");

        public static string PoBDownloadFailed(string why) => T($"Path of Building could not be downloaded: {why}", $"No se pudo descargar Path of Building: {why}");

        public static string PoBInstalledAt(string folder) => T($"installed in {folder}", $"instalado en {folder}");

        public static string PoBNotInstalled => T("not installed; left or right downloads it", "no instalado; izquierda o derecha lo descarga");

        /// <summary>The settings menu's Path of Building actions, by key.</summary>
        public static string PoBActionName(string key) => key switch
        {
            "pob_character" => T("Calculate my character", "Calcular mi personaje"),
            "pob_skill" => T("Skill to calculate", "Habilidad a calcular"),
            _ => T("Download Path of Building", "Descargar Path of Building"),
        };

        public static string PoBAreaLevel => T("the area's level", "el nivel de la zona");

        public static string PoBCharacterHint => T("left or right calculates it; in a menu, L3 held and R3 does the same", "izquierda o derecha lo calcula; en un menú, mantener L3 y pulsar R3 hace lo mismo");

        public static string PoBBiggestSkill => T("the one with the most supports", "la que tiene más soportes");

        public static string PoBOptionsNotListed => T("Path of Building lists them when it calculates your character", "Path of Building las lista cuando calcula tu personaje");

        public static string PoBNotSet => T("not set", "sin fijar");

        /// <summary>A section of Path of Building's Configuration tab.</summary>
        public static string PoBSectionName(string section) => section switch
        {
            "General" => T("General", "General"),
            "Skill Options" => T("Skill options", "Opciones de habilidades"),
            "When In Combat" => T("When in combat", "En combate"),
            "For Effective DPS" => T("The enemy's state, for effective damage", "Estado del enemigo, para el daño efectivo"),
            "Enemy Stats" => T("Enemy stats", "Estadísticas del enemigo"),
            "Quest Rewards" => T("Quest rewards", "Recompensas de misiones"),
            _ => section,
        };

        public static string PoBCounted => T("counted", "se cuenta");

        public static string PoBLeftOut => T("left out", "no se cuenta");

        /// <summary>A flask or charm Path of Building counts in use.</summary>
        public static string PoBInUse => T("in use", "en uso");

        public static string PoBNotInUse => T("not in use", "sin usar");

        public static string PoBNoFlasks => T("No flask or charm worn", "No llevas frascos ni viales");

        /// <summary>The name of a skill's stages entry: "Supercharged Slam, stages".</summary>
        public static string PoBStagesOf(string skill) => T($"{skill}, stages", $"{skill}, etapas");

        public static string PoBStageCount(int count, int most) => T($"{count} of {most}", $"{count} de {most}");

        public static string PoBNoSkills => T("no skill gems", "sin gemas de habilidad");

        /// <summary>The enemy the numbers are against, short, said before them.</summary>
        public static string PoBEnemyWords(PoBEnemy enemy, int areaLevel)
        {
            var level = enemy.Level > 0 ? enemy.Level : areaLevel;
            var who = enemy.Boss switch
            {
                PoBEnemy.StandardBoss => T("a standard boss", "un jefe estándar"),
                PoBEnemy.PinnacleBoss => T("a pinnacle boss", "un jefe de cumbre"),
                PoBEnemy.UberBoss => T("an uber pinnacle boss", "un jefe de cumbre uber"),
                _ => enemy.Rare ? T("a rare enemy", "un enemigo raro") : T("an ordinary enemy", "un enemigo normal"),
            };
            return level > 0 ? T($"against {who} of level {level}", $"contra {who} de nivel {level}") : T($"against {who}", $"contra {who}");
        }

        /// <summary>Path of Building's answers to "Is the enemy a Boss?", each with what it means.</summary>
        public static string PoBBossChoice(string value) => value switch
        {
            PoBEnemy.StandardBoss => T("standard boss: a story or map boss. 30% more elemental resistance, harder hits", "jefe estándar: un jefe de la historia o de un mapa. 30% más de resistencia elemental, golpes más fuertes"),
            PoBEnemy.PinnacleBoss => T("pinnacle boss: an endgame boss. 50% more elemental resistance, more armour and evasion, harder hits", "jefe de cumbre: un jefe del final del juego. 50% más de resistencia elemental, más armadura y evasión, golpes más fuertes"),
            PoBEnemy.UberBoss => T("uber pinnacle boss: as a pinnacle boss, and harder still", "jefe de cumbre uber: como un jefe de cumbre, y aún más duro"),
            _ => T("no boss", "no es un jefe"),
        };

        /// <summary>The character's numbers, said after a calculation.</summary>
        public static string PoBSummary(PoBNumbers numbers, string against)
        {
            var parts = new List<string> { numbers.Ascendancy.Length > 0 ? T($"Path of Building, {numbers.Ascendancy}, {against}", $"Path of Building, {numbers.Ascendancy}, {against}") : T($"Path of Building, {against}", $"Path of Building, {against}") };
            if (numbers.MainSkill.Length > 0)
            {
                // The part calculated beside the skill, as Path of Building's own drop-down shows it ("Perforate, Blood Waves").
                var skill = numbers.MainSkillPart.Length > 0 ? $"{numbers.MainSkill}, {numbers.MainSkillPart}" : numbers.MainSkill;
                // One skill, or the others deal nothing: the two are one number.
                parts.Add(numbers.AllDps <= 0 || Math.Abs(numbers.AllDps - numbers.MainDps) < 0.5
                    ? T($"{skill}: {PoBWhole(numbers.MainDps)} damage per second", $"{skill}: {PoBWhole(numbers.MainDps)} de daño por segundo")
                    : T($"All skills: {PoBWhole(numbers.AllDps)} damage per second. {skill}: {PoBWhole(numbers.MainDps)}",
                        $"Todas las habilidades: {PoBWhole(numbers.AllDps)} de daño por segundo. {skill}: {PoBWhole(numbers.MainDps)}"));
                var ailments = new List<string>();
                if (numbers["BleedDPS"] >= 0.5)
                {
                    ailments.Add(T($"bleeding {PoBWhole(numbers["BleedDPS"])}", $"sangrado {PoBWhole(numbers["BleedDPS"])}"));
                }

                if (numbers["PoisonDPS"] >= 0.5)
                {
                    ailments.Add(T($"poison {PoBWhole(numbers["PoisonDPS"])}", $"veneno {PoBWhole(numbers["PoisonDPS"])}"));
                }

                if (numbers["IgniteDPS"] >= 0.5)
                {
                    ailments.Add(T($"ignite {PoBWhole(numbers["IgniteDPS"])}", $"ignición {PoBWhole(numbers["IgniteDPS"])}"));
                }

                if (ailments.Count > 0)
                {
                    parts.Add(T($"Of that, {string.Join(", ", ailments)}", $"De eso, {string.Join(", ", ailments)}"));
                }
            }

            parts.Add(T($"Life {PoBWhole(numbers["Life"])}, energy shield {PoBWhole(numbers["EnergyShield"])}, mana {PoBWhole(numbers["Mana"])}, spirit {PoBWhole(numbers["Spirit"])}",
                $"Vida {PoBWhole(numbers["Life"])}, escudo de energía {PoBWhole(numbers["EnergyShield"])}, maná {PoBWhole(numbers["Mana"])}, espíritu {PoBWhole(numbers["Spirit"])}"));
            parts.Add(T($"Resistances: fire {PoBSigned(numbers["FireResist"])}, cold {PoBSigned(numbers["ColdResist"])}, lightning {PoBSigned(numbers["LightningResist"])}, chaos {PoBSigned(numbers["ChaosResist"])}",
                $"Resistencias: fuego {PoBSigned(numbers["FireResist"])}, frío {PoBSigned(numbers["ColdResist"])}, rayo {PoBSigned(numbers["LightningResist"])}, caos {PoBSigned(numbers["ChaosResist"])}"));
            parts.Add(T($"Armour {PoBWhole(numbers["Armour"])}, evasion {PoBWhole(numbers["Evasion"])}", $"Armadura {PoBWhole(numbers["Armour"])}, evasión {PoBWhole(numbers["Evasion"])}"));
            var chances = new List<string>();
            if (numbers["EvadeChance"] >= 1)
            {
                chances.Add(T($"evade {PoBWhole(numbers["EvadeChance"])} percent", $"evasión {PoBWhole(numbers["EvadeChance"])} por ciento"));
            }

            if (numbers["EffectiveBlockChance"] >= 1)
            {
                chances.Add(T($"block {PoBWhole(numbers["EffectiveBlockChance"])} percent", $"bloqueo {PoBWhole(numbers["EffectiveBlockChance"])} por ciento"));
            }

            if (numbers["DeflectChance"] >= 1)
            {
                chances.Add(T($"deflect {PoBWhole(numbers["DeflectChance"])} percent", $"desvío {PoBWhole(numbers["DeflectChance"])} por ciento"));
            }

            if (chances.Count > 0)
            {
                parts.Add(T($"Chance to {string.Join(", ", chances)}", $"Probabilidad de {string.Join(", ", chances)}"));
            }

            parts.Add(T($"Effective health {PoBWhole(numbers["TotalEHP"])}. Biggest hit you survive: physical {PoBWhole(numbers["PhysicalMaximumHitTaken"])}, fire {PoBWhole(numbers["FireMaximumHitTaken"])}, cold {PoBWhole(numbers["ColdMaximumHitTaken"])}, lightning {PoBWhole(numbers["LightningMaximumHitTaken"])}, chaos {PoBWhole(numbers["ChaosMaximumHitTaken"])}",
                $"Vida efectiva {PoBWhole(numbers["TotalEHP"])}. Mayor golpe que aguantas: físico {PoBWhole(numbers["PhysicalMaximumHitTaken"])}, fuego {PoBWhole(numbers["FireMaximumHitTaken"])}, frío {PoBWhole(numbers["ColdMaximumHitTaken"])}, rayo {PoBWhole(numbers["LightningMaximumHitTaken"])}, caos {PoBWhole(numbers["ChaosMaximumHitTaken"])}"));
            parts.Add(T($"Strength {PoBWhole(numbers["Str"])}, dexterity {PoBWhole(numbers["Dex"])}, intelligence {PoBWhole(numbers["Int"])}",
                $"Fuerza {PoBWhole(numbers["Str"])}, destreza {PoBWhole(numbers["Dex"])}, inteligencia {PoBWhole(numbers["Int"])}"));
            foreach (var (have, need) in new[] { ("Str", "ReqStr"), ("Dex", "ReqDex"), ("Int", "ReqInt") })
            {
                if (numbers[need] > numbers[have])
                {
                    parts.Add(T($"Not enough {PoBStatName(have)}: {PoBWhole(numbers[need])} needed", $"Falta {PoBStatName(have)}: se necesitan {PoBWhole(numbers[need])}"));
                }
            }

            return Sentences(parts);
        }

        /// <summary>What a change would do: "Wearing it in Ring 1: damage per second +12%, life +30, fire resistance minus 20".</summary>
        public static string PoBChanges(string what, IReadOnlyList<(string Name, double Before, double After)> changes) =>
            changes.Count == 0
                ? T($"{what}: no change", $"{what}: sin cambios")
                : $"{what}: {string.Join(", ", changes.Select(PoBChange))}";

        public static string PoBWearing(string slot) => T($"Wearing it in {slot}", $"Equipándolo en {slot}");

        public static string PoBTaking(string name, int points) => points > 1
            ? T($"Taking {name}, {points} points", $"Tomando {name}, {points} puntos")
            : T($"Taking {name}", $"Tomando {name}");

        public static string PoBRefunding(string name) => T($"Refunding {name}", $"Reembolsando {name}");

        private static string PoBChange((string Name, double Before, double After) change)
        {
            var delta = change.After - change.Before;
            var amount = change.Name switch
            {
                PoBNumbers.AllDpsKey or PoBNumbers.MainDpsKey when change.Before > 0 => PoBPercent(delta / change.Before * 100),
                "EffectiveMovementSpeedMod" => PoBPercent(delta * 100),
                _ => PoBSignedWhole(delta),
            };
            return $"{PoBStatName(change.Name)} {amount}";
        }

        /// <summary>A number's spoken name in a change.</summary>
        public static string PoBStatName(string name) => name switch
        {
            PoBNumbers.AllDpsKey => T("all skills' damage", "daño de todas las habilidades"),
            PoBNumbers.MainDpsKey => T("main skill's damage", "daño de la habilidad principal"),
            "Life" => T("life", "vida"),
            "EnergyShield" => T("energy shield", "escudo de energía"),
            "Mana" => T("mana", "maná"),
            "Spirit" => T("spirit", "espíritu"),
            "TotalEHP" => T("effective health", "vida efectiva"),
            "FireResist" => T("fire resistance", "resistencia al fuego"),
            "ColdResist" => T("cold resistance", "resistencia al frío"),
            "LightningResist" => T("lightning resistance", "resistencia al rayo"),
            "ChaosResist" => T("chaos resistance", "resistencia al caos"),
            "Armour" => T("armour", "armadura"),
            "Evasion" => T("evasion", "evasión"),
            "EffectiveBlockChance" => T("block chance", "probabilidad de bloqueo"),
            "DeflectChance" => T("deflect chance", "probabilidad de desvío"),
            "Str" => T("strength", "fuerza"),
            "Dex" => T("dexterity", "destreza"),
            "Int" => T("intelligence", "inteligencia"),
            _ => T("movement speed", "velocidad de movimiento"),
        };

        private static string PoBWhole(double number) => Math.Round(number).ToString("0", CultureInfo.InvariantCulture);

        private static string PoBSigned(double number) => number < 0 ? T($"minus {PoBWhole(-number)}", $"menos {PoBWhole(-number)}") : PoBWhole(number);

        private static string PoBSignedWhole(double number) => number < 0 ? T($"minus {PoBWhole(-number)}", $"menos {PoBWhole(-number)}") : "+" + PoBWhole(number);

        private static string PoBPercent(double percent) => PoBSignedWhole(percent) + "%";
    }
}
