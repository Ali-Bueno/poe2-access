namespace GameOffsets.Natives
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    ///     Not sure the name of this structure. POE game uses it in a lot of different places
    ///     it might be a stdbucket, std unordered_set or std_unordered_multiset.
    ///     TODO: Create c++ HelloWorld program,
    ///     Create these structures (name it var),
    ///     Fill 1 value,
    ///     Use cheat engine on that HelloWorld Program.
    ///     HINT: use cout << &var << endl; to print memory address.
    ///     NOTE: A reader function that uses this datastructure exists
    ///     in SafeMemoryHandle class. If you modify this datastructure
    ///     modify that function too.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct StdBucket
    {
        // Only the entries are read: 1.0 put a second vector after them, and the count that followed moved (docs/compatibility.md).
        public StdVector Data;
    }
}