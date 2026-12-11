// <copyright file="CodeFieldSearch.cs" company="None">
// Copyright (c) None. All rights reserved.
// </copyright>

namespace GameReader.Utils
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Runtime.InteropServices;

    /// <summary>One instruction sequence of the game's code, with the field's offset as its wildcarded operand.</summary>
    /// <param name="Name">the field, as struct.field.</param>
    /// <param name="Bytes">the sequence, zero where <paramref name="Fixed"/> is false.</param>
    /// <param name="Fixed">the bytes that must match.</param>
    /// <param name="Operand">where the offset lies in the sequence.</param>
    /// <param name="Size">the operand's bytes: 1, 2 or 4.</param>
    public sealed record CodeField(string Name, byte[] Bytes, bool[] Fixed, int Operand, int Size);

    /// <summary>What one sequence read: the value, and where in the code it lies.</summary>
    public readonly record struct CodeReading(int Value, int At);

    /// <summary>
    ///     Reads a struct's offset out of the game's code: a compiled <c>mov eax,[rcx+0x8B0]</c> holds it. Signatures that kept to
    ///     one hit across five builds, from September to November, read 0.5.5f's move of AreaInstance with no measuring
    ///     (docs/research/exe-layouts.md). Pure.
    /// </summary>
    public static class CodeFieldSearch
    {
        private const string OperandMark = "^";
        private const string AnyByte = "??";

        /// <summary>Signatures that must agree: a single hit can be another function's lookalike.</summary>
        private const int MinAgreeing = 2;

        /// <summary>Functions that must read a new place for the field to be moved there.</summary>
        private const int MinFunctionsToMove = 2;

        /// <summary>How many times more functions must read the value than read any other: 3 to 1 stands, 2 to 1 is nothing.</summary>
        private const int Majority = 3;

        /// <summary>Fixed bytes in a row a sequence is looked up by in the one pass over the code.</summary>
        private const int KeySize = sizeof(uint);
        private const int FilterBits = 16;

        // Knuth's multiplicative hash: spreads the keys over the filter.
        private const uint Golden = 0x9E3779B1;

        /// <summary>A pattern as "48 8B 88 ^ ?? ?? ?? ?? 48 8B 11", the mark before the operand.</summary>
        public static CodeField Parse(string name, string pattern, int size = sizeof(int))
        {
            var tokens = pattern.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var operand = Array.IndexOf(tokens, OperandMark);
            var bytes = tokens.Where(token => token != OperandMark).ToArray();
            return new CodeField(
                name,
                bytes.Select(token => token == AnyByte ? (byte)0 : byte.Parse(token, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray(),
                bytes.Select(token => token != AnyByte).ToArray(),
                operand,
                size);
        }

        /// <summary>
        ///     The value the readings settle on, null when they do not: the one most functions read, by three to one against
        ///     all others. Two signatures confirm the field where it was measured; moving it takes two functions, as one
        ///     function a patch rewrote can read another field with every signature it holds.
        /// </summary>
        /// <param name="readings">What each sequence that hit once read.</param>
        /// <param name="measured">The value when the sequences were made.</param>
        /// <param name="functionAt">The function holding a place of the code: its votes count once.</param>
        public static int? Settled(IEnumerable<CodeReading> readings, int measured, Func<int, long> functionAt)
        {
            var values = readings.GroupBy(reading => reading.Value)
                .Select(group => (Value: group.Key, Votes: group.Count(), Functions: group.Select(reading => functionAt(reading.At)).Distinct().Count()))
                .OrderByDescending(value => value.Functions)
                .ToList();
            if (values.Count == 0)
            {
                return null;
            }

            var first = values[0];
            var against = values.Skip(1).Sum(value => value.Functions);
            return first.Votes >= MinAgreeing && first.Functions >= Majority * against
                && (first.Value == measured || first.Functions >= MinFunctionsToMove) ? first.Value : null;
        }

        /// <summary>The offset the code holds, when the sequence appears exactly once; null otherwise, as a second hit could be anything.</summary>
        public static int? Read(ReadOnlySpan<byte> code, CodeField field) => ReadAll(code, new[] { field })[0]?.Value;

        /// <summary>What each sequence reads, in one pass over the code; null for one that does not appear exactly once.</summary>
        public static IReadOnlyList<CodeReading?> ReadAll(ReadOnlySpan<byte> code, IReadOnlyList<CodeField> fields)
        {
            var (hits, count) = (new int[fields.Count], new int[fields.Count]);
            var keyed = new Dictionary<uint, List<(int Field, int At)>>();
            var filter = new bool[1 << FilterBits];
            for (var index = 0; index < fields.Count; index++)
            {
                var (at, length) = LongestFixedRun(fields[index].Fixed);
                if (length < KeySize)
                {
                    Scan(code, fields[index], (at, length), ref hits[index], ref count[index]);
                    continue;
                }

                var key = BitConverter.ToUInt32(fields[index].Bytes, at);
                filter[Slot(key)] = true;
                if (!keyed.TryGetValue(key, out var list))
                {
                    keyed[key] = list = new List<(int, int)>();
                }

                list.Add((index, at));
            }

            for (var at = 0; at <= code.Length - KeySize; at++)
            {
                var key = MemoryMarshal.Read<uint>(code[at..]);
                if (!filter[Slot(key)] || !keyed.TryGetValue(key, out var list))
                {
                    continue;
                }

                foreach (var (index, keyAt) in list)
                {
                    if (count[index] < 2 && Matches(code, at - keyAt, fields[index]))
                    {
                        hits[index] = at - keyAt;
                        count[index]++;
                    }
                }
            }

            var read = new CodeReading?[fields.Count];
            for (var index = 0; index < read.Length; index++)
            {
                read[index] = count[index] == 1 ? new CodeReading(Operand(code, hits[index] + fields[index].Operand, fields[index].Size), hits[index]) : null;
            }

            return read;
        }

        private static int Slot(uint key) => (int)((key * Golden) >> (32 - FilterBits));

        /// <summary>The hits of a sequence with too few fixed bytes in a row for the one pass.</summary>
        private static void Scan(ReadOnlySpan<byte> code, CodeField field, (int At, int Length) run, ref int hit, ref int count)
        {
            var anchor = field.Bytes.AsSpan(run.At, run.Length);
            for (var from = 0; count < 2 && code[from..].IndexOf(anchor) is var found and >= 0; from += found + 1)
            {
                if (Matches(code, from + found - run.At, field))
                {
                    hit = from + found - run.At;
                    count++;
                }
            }
        }

        private static bool Matches(ReadOnlySpan<byte> code, int start, CodeField field)
        {
            if (start < 0 || start + field.Bytes.Length > code.Length)
            {
                return false;
            }

            for (var index = 0; index < field.Bytes.Length; index++)
            {
                if (field.Fixed[index] && code[start + index] != field.Bytes[index])
                {
                    return false;
                }
            }

            return true;
        }

        private static int Operand(ReadOnlySpan<byte> code, int at, int size) => size switch
        {
            sizeof(byte) => code[at],
            sizeof(short) => BitConverter.ToInt16(code[at..]),
            _ => BitConverter.ToInt32(code[at..]),
        };

        private static (int At, int Length) LongestFixedRun(IReadOnlyList<bool> mask)
        {
            var (bestAt, bestLength, at) = (0, 0, -1);
            for (var index = 0; index <= mask.Count; index++)
            {
                if (index < mask.Count && mask[index])
                {
                    at = at < 0 ? index : at;
                }
                else if (at >= 0)
                {
                    (bestAt, bestLength) = index - at > bestLength ? (at, index - at) : (bestAt, bestLength);
                    at = -1;
                }
            }

            return (bestAt, bestLength);
        }
    }
}
