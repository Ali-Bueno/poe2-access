namespace Poe2Accessibility.Services
{
    using System;
    using System.Runtime.InteropServices;
    using System.Threading;

    /// <summary>Only the mixer thread opens, submits and releases waveOut buffers.</summary>
    public sealed partial class AudioCueService
    {
        // Check for a lost callback within one queue even if the device never signals again.
        private const int WaitMs = 50;
        private const uint WaveMapper = 0xFFFFFFFF;
        private const uint CallbackEvent = 0x00050000;
        private const uint HeaderDone = 0x1;
        private const ushort PcmFormat = 1;
        private const int BufferBytes = BufferFrames * Channels * BytesPerSample;
        private static readonly int HeaderSize = Marshal.SizeOf<WaveHeader>();
        private static readonly int FlagsOffset = (int)Marshal.OffsetOf<WaveHeader>(nameof(WaveHeader.Flags));

        private readonly AutoResetEvent bufferDone = new(false);
        private readonly IntPtr[] headers = new IntPtr[BufferCount];
        private IntPtr device;
        private int prepared;

        private void Open()
        {
            var format = new WaveFormat
            {
                FormatTag = PcmFormat,
                Channels = Channels,
                SamplesPerSec = SampleRate,
                AvgBytesPerSec = SampleRate * Channels * BytesPerSample,
                BlockAlign = Channels * BytesPerSample,
                BitsPerSample = BytesPerSample * 8,
            };
            CheckResult(waveOutOpen(out var handle, WaveMapper, ref format, this.bufferDone.SafeWaitHandle.DangerousGetHandle(),
                IntPtr.Zero, CallbackEvent), nameof(waveOutOpen));
            this.device = handle;
            for (var i = 0; i < BufferCount; i++)
            {
                var header = this.headers[i] = Marshal.AllocHGlobal(HeaderSize + BufferBytes);
                Marshal.StructureToPtr(new WaveHeader { Data = header + HeaderSize, BufferLength = BufferBytes }, header, false);
                CheckResult(waveOutPrepareHeader(handle, header, (uint)HeaderSize), nameof(waveOutPrepareHeader));
                this.prepared++;
                this.Submit(header);
            }

            this.available = true;
        }

        private bool Refill()
        {
            var progress = false;
            foreach (var header in this.headers)
            {
                if ((Marshal.ReadInt32(header, FlagsOffset) & HeaderDone) != 0)
                {
                    this.Submit(header);
                    progress = true;
                }
            }

            return progress;
        }

        private void Submit(IntPtr header)
        {
            this.Mix();
            Marshal.Copy(this.pcm, 0, header + HeaderSize, this.pcm.Length);
            CheckResult(waveOutWrite(this.device, header, (uint)HeaderSize), nameof(waveOutWrite));
        }

        private static void CheckResult(int result, string operation)
        {
            if (result != 0)
            {
                throw new InvalidOperationException($"{operation} returned {result}");
            }
        }

        private void Close()
        {
            this.available = false;
            lock (this.voices)
            {
                this.voices.Clear();
            }

            if (this.device == IntPtr.Zero)
            {
                return;
            }

            waveOutReset(this.device);
            for (var i = 0; i < BufferCount; i++)
            {
                var header = this.headers[i];
                // Never free memory the driver might still be playing.
                if (i >= this.prepared || waveOutUnprepareHeader(this.device, header, (uint)HeaderSize) == 0)
                {
                    Marshal.FreeHGlobal(header);
                }

                this.headers[i] = IntPtr.Zero;
            }

            this.prepared = 0;
            waveOutClose(this.device);
            this.device = IntPtr.Zero;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveFormat
        {
            public ushort FormatTag;
            public ushort Channels;
            public uint SamplesPerSec;
            public uint AvgBytesPerSec;
            public ushort BlockAlign;
            public ushort BitsPerSample;
            public ushort ExtraSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHeader
        {
            public IntPtr Data;
            public uint BufferLength;
            public uint BytesRecorded;
            public IntPtr User;
            public uint Flags;
            public uint Loops;
            public IntPtr Next;
            public IntPtr Reserved;
        }

        [DllImport("winmm.dll")]
        private static extern int waveOutOpen(out IntPtr device, uint deviceId, ref WaveFormat format, IntPtr callback, IntPtr instance, uint flags);

        [DllImport("winmm.dll")]
        private static extern int waveOutPrepareHeader(IntPtr device, IntPtr header, uint size);

        [DllImport("winmm.dll")]
        private static extern int waveOutUnprepareHeader(IntPtr device, IntPtr header, uint size);

        [DllImport("winmm.dll")]
        private static extern int waveOutWrite(IntPtr device, IntPtr header, uint size);

        [DllImport("winmm.dll")]
        private static extern int waveOutReset(IntPtr device);

        [DllImport("winmm.dll")]
        private static extern int waveOutClose(IntPtr device);
    }
}
