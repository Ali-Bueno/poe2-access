namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>What one reading of the passive tree's allocated list says about where the list is.</summary>
    public enum AllocatedVerdict
    {
        /// <summary>Nothing allocated, too few ids to tell, or a list between right and wrong: judged again later.</summary>
        Unjudged,

        /// <summary>
        ///     No list reads where measured at all (no vector there): the place is another field, so the list is looked for.
        ///     1.0 (build 27312575) moved the list 8 bytes on, and +0x1A8 then read the vector's own pointers off by one
        ///     (0, its first, its last): taken for "nothing allocated", nothing was searched and no node read as allocated.
        /// </summary>
        Absent,

        /// <summary>The list where measured names the graph's nodes.</summary>
        Kept,

        /// <summary>The list where measured names under one in ten of them: it is another list.</summary>
        Broken,
    }

    /// <summary>
    ///     Judges the passive tree's allocated list by the graph ids it holds. A node a class sees in another's place
    ///     (<see cref="PassiveOverrides"/>) may stand in the list under an id the graph's records do not give, so a right list can
    ///     hold a few unknown ids; a list read at a wrong place holds almost none that are known (few u16 values are graph ids).
    ///     Between the two nothing is decided, and only a list every id of which is known can take the place. Pure.
    /// </summary>
    public static class AllocatedListCheck
    {
        /// <summary>The entry size's name in the layout report.</summary>
        public const string EntriesPart = "passive tree allocation entries";

        /// <summary>The entry sizes tried, smallest first: a list's entries hold a graph id in their low 16 bits.</summary>
        public static readonly int[] EntrySizes = { 2, 4, 8 };

        /// <summary>
        ///     The list's entry size: the smallest at which every entry names a node of the graph, each once (field audit K9).
        ///     The smallest, since a list read at twice its size names nodes too (every other one); read at half, the entries'
        ///     upper halves name none. Null when no size does, or the list is too short to tell.
        /// </summary>
        public static int? EntrySize(Func<int, IReadOnlyCollection<int>?> readAt, IReadOnlySet<int> known) =>
            EntrySizes.Cast<int?>().FirstOrDefault(size => Strong(readAt(size!.Value), known));

        /// <summary>The low 16 bits of each entry of <paramref name="entrySize"/> bytes: the graph ids an allocated list holds.</summary>
        public static List<int> IdsAt(ReadOnlySpan<byte> raw, int entrySize)
        {
            var ids = new List<int>(raw.Length / entrySize);
            for (var at = 0; at + entrySize <= raw.Length; at += entrySize)
            {
                ids.Add(System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(raw[at..]));
            }

            return ids;
        }

        /// <summary>A list this small proves nothing either way unless every id is known.</summary>
        public const int MinJudged = 3;

        /// <summary>One id in ten may be unknown in a list that is kept (and always one).</summary>
        private const int UnknownPerKnown = 10;

        /// <summary>The graph's ids are usable once most records gave one: a tree whose rows were not readable yet judges nothing.</summary>
        public static bool IdsUsable(int ids, int records) => records > 0 && ids * 2 >= records;

        /// <summary>
        ///     The ids a list may hold once the game's files give the graph's (<see cref="PassiveTreeCatalog.GraphIds"/>): every
        ///     node of the files, and what the rows in memory add, the ids of the nodes a class sees in others' place.
        /// </summary>
        public static IReadOnlySet<int> AllIds(IReadOnlySet<int> fromFiles, IReadOnlySet<int> fromRows)
        {
            var all = new HashSet<int>(fromFiles);
            all.UnionWith(fromRows);
            return all;
        }

        /// <summary>What the list where measured says; <paramref name="list"/> is null when no list reads there (<see cref="AllocatedVerdict.Absent"/>).</summary>
        public static AllocatedVerdict Judge(IReadOnlyCollection<int>? list, IReadOnlySet<int> known)
        {
            if (list == null)
            {
                return AllocatedVerdict.Absent;
            }

            if (list.Count == 0)
            {
                return AllocatedVerdict.Unjudged;
            }

            var named = list.Count(known.Contains);
            var unknown = list.Count - named;
            if (unknown == 0 || (named >= MinJudged - 1 && unknown <= System.Math.Max(1, list.Count / UnknownPerKnown)))
            {
                return AllocatedVerdict.Kept;
            }

            return list.Count >= MinJudged && named * UnknownPerKnown < list.Count ? AllocatedVerdict.Broken : AllocatedVerdict.Unjudged;
        }

        /// <summary>A list that may take the measured one's place: several ids, each once, every one a node of the graph.</summary>
        public static bool Strong(IReadOnlyCollection<int>? list, IReadOnlySet<int> known) =>
            list is { Count: >= MinJudged } && list.All(known.Contains) && list.Distinct().Count() == list.Count;

        /// <summary>
        ///     A list too short for <see cref="Strong"/> (a new character's first points) that may still take the place: known ids,
        ///     each once, hanging from a start by the graph's links; an id with no links (a node a quest grants) rides along.
        /// </summary>
        public static bool Rooted(IReadOnlyCollection<int>? list, IReadOnlySet<int> known, Func<int, IReadOnlyCollection<int>> linksOf, Func<int, bool> isRoot)
        {
            if (list is not { Count: > 0 and < MinJudged } || !list.All(known.Contains) || list.Distinct().Count() != list.Count)
            {
                return false;
            }

            var reached = new HashSet<int>();
            for (var grew = true; grew;)
            {
                grew = false;
                foreach (var id in list.Where(id => !reached.Contains(id) && linksOf(id).Any(other => isRoot(other) || reached.Contains(other))).ToList())
                {
                    grew |= reached.Add(id);
                }
            }

            return reached.Count > 0 && list.All(id => reached.Contains(id) || linksOf(id).Count == 0);
        }
    }
}
