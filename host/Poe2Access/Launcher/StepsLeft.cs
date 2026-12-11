namespace Poe2Access;

using System.Collections.Generic;
using System.Linq;

/// <summary>The steps still to finish. Several run at once and end out of order, so a count does not say which one works.</summary>
internal sealed class StepsLeft(IEnumerable<string> order)
{
    private readonly List<string> names = [.. order];

    /// <summary>The first step not done, the one started longest ago; null when none is left.</summary>
    public string? First
    {
        get
        {
            lock (this.names)
            {
                return this.names.FirstOrDefault();
            }
        }
    }

    public void Done(string name)
    {
        lock (this.names)
        {
            this.names.Remove(name);
        }
    }
}
