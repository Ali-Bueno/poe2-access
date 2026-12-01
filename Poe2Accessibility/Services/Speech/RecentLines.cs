namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>Pure: whether a line, by its key, was said within a window; a fresh one is noted as said.</summary>
    public sealed class RecentLines
    {
        private readonly int windowMs;
        private readonly Dictionary<string, long> said = new(System.StringComparer.Ordinal);

        public RecentLines(int windowMs) => this.windowMs = windowMs;

        /// <summary>True, and noted, when <paramref name="key"/> was not said in the window; false for a repeat.</summary>
        public bool Fresh(string key, long now)
        {
            foreach (var old in this.said.Where(line => now - line.Value >= this.windowMs).Select(line => line.Key).ToList())
            {
                this.said.Remove(old);
            }

            if (this.said.ContainsKey(key))
            {
                return false;
            }

            this.said[key] = now;
            return true;
        }

        public void Clear() => this.said.Clear();
    }
}
