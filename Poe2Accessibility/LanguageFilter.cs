namespace Poe2Accessibility
{
    using System;
        using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;

    /// <summary>
    ///     Cuts the languages the mod does not speak out of a catalog's JSON text before it is parsed, so their strings are
    ///     never built: a { language: { key: text } } table keeps the languages asked for (the mod's, English the fallback,
    ///     the game's).
    /// </summary>
    public static class LanguageFilter
    {
        private const string English = "en";

        private const byte Comma = (byte)',';

        /// <summary>
        ///     The JSON with every language object other than the kept ones removed. A language object is an object with an
        ///     "en" property whose first property is a language code, so an id that happens to read as one ("es") stays.
        /// </summary>
        public static byte[] Keep(ReadOnlySpan<byte> json, IReadOnlyCollection<string> kept)
        {
            var output = new MemoryStream(json.Length / 4);
            var copied = 0;
            var reader = new Utf8JsonReader(json);
            var tables = new Stack<bool>();
            while (reader.Read())
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.StartObject:
                        tables.Push(IsLanguageTable(reader));
                        break;
                    case JsonTokenType.EndObject:
                        tables.Pop();
                        break;
                    case JsonTokenType.StartArray:
                        tables.Push(false);
                        break;
                    case JsonTokenType.EndArray:
                        tables.Pop();
                        break;
                    case JsonTokenType.PropertyName when tables.Peek() && IsDropped(reader, kept):
                        var start = (int)reader.TokenStartIndex;
                        reader.Read();
                        reader.Skip();
                        var end = (int)reader.BytesConsumed;
                        output.Write(json[copied..start]);
                        copied = DropSeparator(json, output, end);
                        break;
                }
            }

            output.Write(json[copied..]);
            return output.ToArray();
        }

        private static bool IsDropped(Utf8JsonReader name, IReadOnlyCollection<string> kept)
        {
            if (!IsCode(name))
            {
                return false;
            }

            foreach (var code in kept)
            {
                if (name.ValueTextEquals(code))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsCode(Utf8JsonReader name)
        {
            foreach (var code in Localization.Languages)
            {
                if (name.ValueTextEquals(code))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether the object a reader has just opened is a language table; the reader is a copy, so it is not moved.</summary>
        private static bool IsLanguageTable(Utf8JsonReader reader)
        {
            if (!reader.Read() || reader.TokenType != JsonTokenType.PropertyName || !IsCode(reader))
            {
                return false;
            }

            do
            {
                if (reader.ValueTextEquals(English))
                {
                    return true;
                }

                reader.Read();
                reader.Skip();
            }
            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName);

            return false;
        }

        /// <summary>
        ///     Takes the comma that followed the dropped property with it, or, for the last one, the comma already written
        ///     before it; returns where the copying resumes.
        /// </summary>
        private static int DropSeparator(ReadOnlySpan<byte> json, MemoryStream written, int end)
        {
            var after = end;
            while (IsSpace(json[after]))
            {
                after++;
            }

            if (json[after] == Comma)
            {
                return after + 1;
            }

            var buffer = written.GetBuffer();
            var before = (int)written.Length - 1;
            while (before >= 0 && IsSpace(buffer[before]))
            {
                before--;
            }

            if (before >= 0 && buffer[before] == Comma)
            {
                written.SetLength(before);
            }

            return end;
        }

        private static bool IsSpace(byte value) => value is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n';
    }
}
