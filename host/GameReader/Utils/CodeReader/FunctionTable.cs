// <copyright file="FunctionTable.cs" company="None">
// Copyright (c) None. All rights reserved.
// </copyright>

namespace GameReader.Utils.CodeReader
{
    using System;
    using System.Buffers.Binary;
    using System.Collections.Generic;

    /// <summary>The exe's <c>.pdata</c>: the fragments its functions are compiled to, and which function holds an address.</summary>
    public sealed class FunctionTable
    {
        private const int FunctionRowSize = 12;

        // UNWIND_INFO: flags in the top five bits of byte 0, the code count in byte 2, codes from byte 4, two bytes each.
        private const int UnwindFlagShift = 3;
        private const int ChainInfoFlag = 4;
        private const int UnwindCountAt = 2;
        private const int UnwindCodesAt = 4;
        private const int UnwindCodeSize = 2;
        private const int MaxChain = 16;

        private readonly PeImage image;
        private readonly int[] begin;
        private readonly int[] end;
        private readonly int[] unwind;

        public FunctionTable(PeImage image)
        {
            this.image = image;
            (this.begin, this.end, this.unwind) = Rows(image);
        }

        /// <summary>Gets the number of fragments.</summary>
        public int Count => this.begin.Length;

        /// <summary>The fragment at a position of the sorted table.</summary>
        public (long Start, long End) this[int index] => (this.begin[index], this.end[index]);

        /// <summary>The position of the fragment holding the RVA; -1 when none does (a leaf).</summary>
        public int IndexOf(long rva) => this.Before(rva) is var index and >= 0 && rva < this.end[index] ? index : -1;

        /// <summary>The start of the function holding the RVA, through chained unwind data; null for a leaf.</summary>
        public long? StartOf(long rva)
        {
            var index = this.IndexOf(rva);
            if (index < 0)
            {
                return null;
            }

            var (start, info) = ((long)this.begin[index], (long)this.unwind[index]);
            for (var depth = 0; depth < MaxChain && (info & 1) == 0 && ((this.image.Byte(info) >> UnwindFlagShift) & ChainInfoFlag) != 0; depth++)
            {
                var count = this.image.Byte(info + UnwindCountAt);
                var parent = info + UnwindCodesAt + (((count + 1) & ~1) * UnwindCodeSize);
                (start, info) = (this.image.UInt32(parent), this.image.UInt32(parent + (2 * sizeof(uint))));
            }

            return start;
        }

        /// <summary>
        ///     What tells one function's code from another's: where the function holding the RVA starts, or for a leaf where
        ///     the fragment before it ends, so leaves side by side count as one.
        /// </summary>
        public long Owner(long rva) => this.StartOf(rva) ?? (this.Before(rva) is var index and >= 0 ? this.end[index] : 0);

        /// <summary>The last fragment starting at or before the RVA; -1 when none does.</summary>
        private int Before(long rva)
        {
            var (low, high) = (0, this.begin.Length);
            while (low < high)
            {
                var middle = (low + high) >>> 1;
                (low, high) = this.begin[middle] <= rva ? (middle + 1, high) : (low, middle);
            }

            return low - 1;
        }

        private static (int[] Begin, int[] End, int[] Unwind) Rows(PeImage image)
        {
            var table = image.Bytes(image.Exceptions.Start, image.Exceptions.VirtualSize);
            var rows = new List<(int Begin, int End, int Unwind)>(table.Length / FunctionRowSize);
            for (var at = 0; at + FunctionRowSize <= table.Length; at += FunctionRowSize)
            {
                var row = table.Slice(at, FunctionRowSize);
                var start = BinaryPrimitives.ReadInt32LittleEndian(row);
                if (start != 0)
                {
                    rows.Add((start, BinaryPrimitives.ReadInt32LittleEndian(row[sizeof(int)..]), BinaryPrimitives.ReadInt32LittleEndian(row[(2 * sizeof(int))..])));
                }
            }

            rows.Sort((left, right) => left.Begin.CompareTo(right.Begin));
            var (begins, ends, unwinds) = (new int[rows.Count], new int[rows.Count], new int[rows.Count]);
            for (var index = 0; index < rows.Count; index++)
            {
                (begins[index], ends[index], unwinds[index]) = rows[index];
            }

            return (begins, ends, unwinds);
        }
    }
}
