namespace Poe2Accessibility.Services
{
    using System;
    using System.Runtime.InteropServices;
    using System.Threading;

    /// <summary>Checks the default render device and the user's spatial format away from the mixer.</summary>
    internal sealed class WindowsAudioRoute : IDisposable
    {
        // Follow a settings change within a second, without querying Windows for every 23 ms buffer.
        private const int PollMs = 1000;
        private readonly PluginLog log;
        private readonly Timer timer;
        private volatile AudioRoute? current;
        private int reading;
        private bool warned;

        public WindowsAudioRoute(PluginLog log)
        {
            this.log = log;
            this.Poll(null);
            this.timer = new Timer(this.Poll, null, PollMs, PollMs);
        }

        public AudioRoute? Current => this.current;

        public void Dispose() => this.timer.Dispose();

        private void Poll(object? state)
        {
            if (Interlocked.Exchange(ref this.reading, 1) != 0)
            {
                return;
            }

            try
            {
                this.current = Read();
            }
            catch (Exception ex)
            {
                // The WinRT query is optional (notably under Wine). Keep waveOut and its stall check running.
                if (!this.warned)
                {
                    this.log.Warn($"Audio cues: cannot check the Windows playback device ({ex.Message})");
                    this.warned = true;
                }
            }
            finally
            {
                Volatile.Write(ref this.reading, 0);
            }
        }

        // Windows SDK winrt/windows.media.devices.idl and windows.media.audio.idl, after IInspectable's six slots.
        private const int InspectableSlots = 6;
        private const int GetDefaultAudioRenderId = InspectableSlots + 4;
        private const int GetForDeviceId = InspectableSlots;
        private const int ActiveSpatialAudioFormat = InspectableSlots + 3;
        private const int DefaultSpatialAudioFormat = InspectableSlots + 4;
        private const int DefaultRole = 0;
        private const int MultiThreaded = 1;

        private static unsafe AudioRoute Read()
        {
            Marshal.ThrowExceptionForHR(RoInitialize(MultiThreaded));
            nint factory = 0, id = 0;
            try
            {
                factory = Factory("Windows.Media.Devices.MediaDevice", new Guid("AA2D9A40-909F-4BBA-BF8B-0C0D296F14F0"));
                var getId = (delegate* unmanaged[Stdcall]<nint, int, nint*, int>)(*(nint**)factory)[GetDefaultAudioRenderId];
                Marshal.ThrowExceptionForHR(getId(factory, DefaultRole, &id));
                var device = Text(id);
                return id == 0 ? new AudioRoute(device) : WithSpatialFormats(device, id);
            }
            finally
            {
                WindowsDeleteString(id);
                if (factory != 0)
                {
                    Marshal.Release(factory);
                }
                RoUninitialize();
            }
        }

        private static unsafe AudioRoute WithSpatialFormats(string device, nint id)
        {
            nint factory = 0, config = 0, selected = 0, active = 0;
            try
            {
                factory = Factory("Windows.Media.Audio.SpatialAudioDeviceConfiguration", new Guid("3EC37F7B-936D-4E04-9728-2827D9F758C4"));
                var getConfig = (delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)(*(nint**)factory)[GetForDeviceId];
                if (getConfig(factory, id, &config) < 0 || config == 0)
                {
                    return new AudioRoute(device);
                }

                var getSelected = (delegate* unmanaged[Stdcall]<nint, nint*, int>)(*(nint**)config)[DefaultSpatialAudioFormat];
                var getActive = (delegate* unmanaged[Stdcall]<nint, nint*, int>)(*(nint**)config)[ActiveSpatialAudioFormat];
                return new AudioRoute(device,
                    getSelected(config, &selected) >= 0 ? Text(selected) : null,
                    getActive(config, &active) >= 0 ? Text(active) : null);
            }
            catch (COMException)
            {
                // Older Windows versions and some endpoints have no spatial configuration.
                return new AudioRoute(device);
            }
            finally
            {
                WindowsDeleteString(active);
                WindowsDeleteString(selected);
                if (config != 0)
                {
                    Marshal.Release(config);
                }

                if (factory != 0)
                {
                    Marshal.Release(factory);
                }
            }
        }

        private static nint Factory(string name, Guid iid)
        {
            Marshal.ThrowExceptionForHR(WindowsCreateString(name, name.Length, out var className));
            try
            {
                Marshal.ThrowExceptionForHR(RoGetActivationFactory(className, in iid, out var factory));
                return factory;
            }
            finally
            {
                WindowsDeleteString(className);
            }
        }

        private static string Text(nint value) => Marshal.PtrToStringUni(WindowsGetStringRawBuffer(value, out var length), length) ?? string.Empty;

        [DllImport("combase.dll")]
        private static extern int RoInitialize(int type);

        [DllImport("combase.dll")]
        private static extern void RoUninitialize();

        [DllImport("combase.dll")]
        private static extern int RoGetActivationFactory(nint className, in Guid iid, out nint factory);

        [DllImport("combase.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int WindowsCreateString(string source, int length, out nint value);

        [DllImport("combase.dll")]
        private static extern nint WindowsGetStringRawBuffer(nint value, out int length);

        [DllImport("combase.dll")]
        private static extern int WindowsDeleteString(nint value);
    }
}
