namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>
    ///     Where a dat key keeps its file and the file its name, and where a struct keeps a key, found by the table the file
    ///     names (<see cref="DatKey"/>, <see cref="DatKeySite"/>): pure, so the tests run it on synthetic memory.
    /// </summary>
    public static class DatKeySearch
    {
        /// <summary>How far into a key and into its file, and either side of a struct's measured key, things are looked for.</summary>
        public const int Reach = 0x40;

        // An MSVC wide string (pointer or inline text, size, capacity) as the file holds its name.
        private const int StringBytes = 0x20;

        /// <summary>
        ///     Where the key at <paramref name="key"/> keeps its file and the file its name, nearest <paramref name="near"/>, when
        ///     they name <paramref name="table"/>; null when none does. The row stays first: a key begins with it.
        /// </summary>
        public static (int File, int Name)? KeyLayout(Func<IntPtr, int, byte[]> read, Func<IntPtr, string?> text, IntPtr key, (int File, int Name) near, string table)
        {
            var block = read(key, Reach);
            if (block.Length < Reach)
            {
                return null;
            }

            (int File, int Name)? found = null;
            OffsetSearch.First(near.File, Reach, IntPtr.Size, at =>
            {
                var file = at + IntPtr.Size <= Reach ? new IntPtr(BitConverter.ToInt64(block, at)) : IntPtr.Zero;
                if (file == IntPtr.Zero)
                {
                    return false;
                }

                var name = OffsetSearch.First(near.Name, Reach, IntPtr.Size, place =>
                    place + StringBytes <= Reach && string.Equals(text(file + place), table, StringComparison.OrdinalIgnoreCase));
                found = name is { } place ? (at, place) : null;
                return found is not null;
            }, IntPtr.Size);
            return found;
        }

        /// <summary>
        ///     The place nearest <paramref name="near"/>, within <see cref="Reach"/> and not before 0, other than it, where
        ///     <paramref name="reads"/> finds a key of the table; null when none does.
        /// </summary>
        public static int? Site(int near, Func<int, bool> reads) => OffsetSearch.First(near, Reach, IntPtr.Size, at => at != near && reads(at));

        /// <summary>
        ///     A struct's key where a site stands (<paramref name="now"/>), and where it was measured first when a search moved
        ///     it: a move taken from structs not filled in yet ends at the first struct whose key reads where measured (the
        ///     player's skills at an area's load held only their supports' level keys, at +0x1F0, and every skill id read wrong
        ///     or not at all until the game closed, 2026-12-03). <paramref name="rowAt"/> gives the row a key there leads to
        ///     (0: no key of the table); null when neither place reads.
        /// </summary>
        public static (long Row, int At)? Read(int now, int measured, Func<int, long> rowAt)
        {
            if (now != measured && rowAt(measured) is var home and not 0)
            {
                return (home, measured);
            }

            return rowAt(now) is var row and not 0 ? (row, now) : null;
        }

        /// <summary>
        ///     How far a struct's fields moved, from how far each of its keys was proved to (null: not proved yet, which says
        ///     nothing): the one move they all share; 0 when none is proved or two differ, one proved where it was measured
        ///     among them, as nothing is guessed between them.
        /// </summary>
        public static int SharedMove(params int?[] moves)
        {
            int? shared = null;
            foreach (var move in moves)
            {
                if (move is not { } proved)
                {
                    continue;
                }

                if (shared is { } known && known != proved)
                {
                    return 0;
                }

                shared = proved;
            }

            return shared ?? 0;
        }

        /// <summary>A struct is searched whole this far when its key is not near where measured: twice as far as that, and at least this.</summary>
        public const int MinWide = 0x200;

        /// <summary>
        ///     The place of a key of the table anywhere in the struct, for when none is within <see cref="Reach"/>:
        ///     <paramref name="rowAt"/> gives the row a key there leads to (0: no key of the table). A struct that holds keys to
        ///     two different rows is not chosen between (null); several places of one row give the nearest.
        /// </summary>
        public static int? SiteWide(int near, Func<int, long> rowAt) =>
            OffsetSearch.Only(near, 0, Math.Max(2 * near, MinWide), IntPtr.Size, at => rowAt(at) != 0, rowAt);
    }
}
