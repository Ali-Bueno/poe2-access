namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>Identification may rebuild a server slot without changing the item occupying its cell.</summary>
    internal readonly record struct InventoryArrival(IntPtr Entity, int Count, (int X, int Y, string Base)? Place)
    {
        public int PreviousCount(IEnumerable<InventoryArrival> departed)
        {
            if (this.Place is { } place)
            {
                foreach (var old in departed)
                {
                    if (old.Place == place)
                    {
                        return old.Count;
                    }
                }
            }

            return 0;
        }
    }
}
