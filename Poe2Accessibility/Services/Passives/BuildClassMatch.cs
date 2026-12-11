namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>Whether a build plan is for a character's class: a plan of another class is never the character's build.</summary>
    public static class BuildClassMatch
    {
        /// <summary>The class a plan is for: its ascendancy's class ("Mercenary3" is Mercenary's), else its ascendancy nodes'; null when it names none.</summary>
        public static string? PlanClass(BuildPlan plan, PassiveTreeCatalog catalog)
        {
            var ascendancy = plan.Ascendancy.Length > 0
                ? plan.Ascendancy
                : plan.Passives.Select(passive => catalog.ById(passive.Id)?.AscendancyId).FirstOrDefault(id => !string.IsNullOrEmpty(id)) ?? string.Empty;
            var name = ascendancy.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            return name.Length > 0 ? name : null;
        }

        /// <summary>
        ///     Whether the plan's class is known and not <paramref name="characterClass"/> (English name); false when either is
        ///     unknown, so a plan whose class cannot be told stays the character's.
        /// </summary>
        public static bool Differs(string? planClass, string characterClass, IReadOnlySet<string> knownClasses) =>
            characterClass.Length > 0 && planClass != null && knownClasses.Contains(planClass)
            && !string.Equals(planClass, characterClass, StringComparison.OrdinalIgnoreCase);
    }
}
