namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>Recover a displaced choice list without treating a new character or a transient read as a lost field.</summary>
    public sealed class PassiveChoiceSearch(int retryMs, int failuresToSay)
    {
        private IntPtr state;
        private long retryAt;
        private int failures;

        public int Expected { get; private set; }

        public bool Missing => this.failures >= failuresToSay;

        public void Reset()
        {
            this.state = IntPtr.Zero;
            this.retryAt = this.failures = this.Expected = 0;
        }

        public (int Offset, Dictionary<int, int> Choices)? Resolve(IntPtr owner, long now, int current, int step, int limit,
            IReadOnlySet<int> allocated, PassiveTreeCatalog tree, Func<int, uint[]?> read)
        {
            if (owner != this.state)
            {
                this.Reset();
                this.state = owner;
            }

            Dictionary<int, int>? At(int offset) => read(offset) is { Length: > 0 } entries
                ? PassiveChoices.Read(entries, tree.GraphIds, tree.VariantIds) : null;

            // Always check the known position, even during the cooldown or after a warning.
            if (At(current) is { } here && PassiveChoices.Matches(here, allocated, tree, searching: false))
            {
                this.retryAt = this.failures = 0;
                return (current, here);
            }

            this.Expected = allocated.Count(id => tree.ByGraphId(id)?.Offers == PassiveTreeCatalog.AttributeVariantType);
            if (this.Expected == 0)
            {
                this.failures = 0;
                if (!allocated.Any(id => tree.ByGraphId(id)?.Offers != null))
                {
                    this.retryAt = 0;
                    return null;
                }
            }

            if (now < this.retryAt)
            {
                return null;
            }

            this.retryAt = now + retryMs;
            Dictionary<int, int>? match = null;
            bool Fits(int offset)
            {
                if (offset == current || At(offset) is not { } candidate || !PassiveChoices.Matches(candidate, allocated, tree, searching: true))
                {
                    return false;
                }

                match = candidate;
                return true;
            }

            if (OffsetSearch.Only(current, 0, limit, step, Fits) is { } found && match != null)
            {
                this.retryAt = this.failures = 0;
                return (found, match);
            }

            // An optional choice (e.g. an ascendancy selector) may not have been made yet.
            this.failures = this.Expected > 0 ? this.failures + 1 : 0;
            return null;
        }
    }
}
