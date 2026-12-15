// <copyright file="MappedFile.cs" company="None">
// Copyright (c) None. All rights reserved.
// </copyright>

namespace GameReader.Utils.CodeReader
{
    using System;
    using System.Buffers;
    using System.IO;
    using System.IO.MemoryMappedFiles;

    /// <summary>A file read through a view of it, so its bytes never sit in the managed heap.</summary>
    public sealed unsafe class MappedFile : IDisposable
    {
        private readonly MemoryMappedFile mapping;
        private readonly MemoryMappedViewAccessor view;
        private readonly byte* start;
        private readonly Manager manager;

        private MappedFile(MemoryMappedFile mapping, MemoryMappedViewAccessor view, int length)
        {
            (this.mapping, this.view) = (mapping, view);
            view.SafeMemoryMappedViewHandle.AcquirePointer(ref this.start);
            this.manager = new Manager(this.start, length);
        }

        /// <summary>Gets the file's bytes.</summary>
        public ReadOnlyMemory<byte> Bytes => this.manager.Memory;

        /// <summary>Maps <paramref name="path"/> for reading.</summary>
        /// <exception cref="InvalidDataException">the file is empty or too big for one view.</exception>
        public static MappedFile Open(string path)
        {
            var length = new FileInfo(path).Length;
            if (length <= 0 || length > int.MaxValue)
            {
                throw new InvalidDataException($"{path}: {length} bytes cannot be read as one image");
            }

            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var mapping = MemoryMappedFile.CreateFromFile(stream, null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, false);
            return new MappedFile(mapping, mapping.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read), (int)length);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            this.view.SafeMemoryMappedViewHandle.ReleasePointer();
            this.view.Dispose();
            this.mapping.Dispose();
        }

        private sealed class Manager : MemoryManager<byte>
        {
            private readonly byte* start;
            private readonly int length;

            public Manager(byte* start, int length)
            {
                this.start = start;
                this.length = length;
            }

            public override Span<byte> GetSpan() => new(this.start, this.length);

            public override MemoryHandle Pin(int elementIndex = 0) => new(this.start + elementIndex);

            public override void Unpin()
            {
            }

            protected override void Dispose(bool disposing)
            {
            }
        }
    }
}
