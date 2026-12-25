namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using System.Threading;
    using GameReader.Utils;
    using Nefarius.ViGEm.Client;
    using Nefarius.ViGEm.Client.Targets;
    using Nefarius.ViGEm.Client.Targets.Xbox360;

    /// <summary>
    ///     The keyboard as a controller. A low-level keyboard hook, on a thread of its own, swallows the keys of the layout
    ///     (<see cref="KeyboardLayout"/>) while the game is in front and turns them into a virtual Xbox 360 pad's state, so
    ///     the game never sees a key and stays in controller mode (any key it saw would switch it to keyboard and mouse).
    ///     The mod's gesture keys are swallowed too and handed to the core through <see cref="TryTake"/>, to run on the
    ///     frame's own thread. Keys are left alone while the switch is off, the game is behind another window, or a text
    ///     field has the focus (<see cref="TextInput"/>); a key swallowed going down is swallowed going up, and one that
    ///     went down unswallowed comes up unswallowed, so the game never has a key stuck.
    ///     Needs the ViGEmBus driver; <see cref="Start"/> says when it is missing.
    /// </summary>
    public sealed class KeyboardInput : IDisposable
    {
        private const int WhKeyboardLl = 13;
        private const int WmKeyDown = 0x100;
        private const int WmKeyUp = 0x101;
        private const int WmSysKeyDown = 0x104;
        private const int WmSysKeyUp = 0x105;
        private const int WmQuit = 0x12;
        private const uint InjectedFlag = 0x10;

        private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

        [DllImport("user32")]
        private static extern IntPtr SetWindowsHookEx(int id, HookProc callback, IntPtr module, uint threadId);

        [DllImport("user32")]
        private static extern bool UnhookWindowsHookEx(IntPtr hook);

        [DllImport("user32")]
        private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

        [DllImport("user32")]
        private static extern int GetMessage(out Message message, IntPtr window, uint min, uint max);

        [DllImport("user32")]
        private static extern bool PostThreadMessage(uint threadId, uint message, UIntPtr wParam, IntPtr lParam);

        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string? name);

        [DllImport("kernel32")]
        private static extern uint GetCurrentThreadId();

        [StructLayout(LayoutKind.Sequential)]
        private struct Message
        {
            public IntPtr Window;
            public uint Id;
            public UIntPtr WParam;
            public IntPtr LParam;
            public uint Time;
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyEvent
        {
            public uint VirtualKey;
            public uint Scan;
            public uint Flags;
            public uint Time;
            public UIntPtr Extra;
        }

        private readonly object gate = new();
        private readonly Dictionary<uint, KeyboardAction> map;
        private readonly HashSet<KeyboardAction> down = new();
        private readonly HashSet<uint> swallowed = new();
        private readonly ConcurrentQueue<KeyboardEvent> events = new();
        private readonly Action<string> log;
        private HookProc? callback;
        private IntPtr hook;
        private Thread? thread;
        private uint threadId;
        private ViGEmClient? client;
        private IXbox360Controller? pad;
        private bool togglePassedThrough;
        private volatile bool enabled = true;
        private volatile bool gameInFront;
        private volatile bool textInput;
        private bool disposed;

        public KeyboardInput(Dictionary<uint, KeyboardAction> map, Action<string> log)
        {
            this.map = map;
            this.log = log;
        }

        /// <summary>What the hook hands the core: a gesture to run, or the switch turned.</summary>
        public readonly record struct KeyboardEvent(PadGesture? Gesture, bool? SwitchedTo);

        /// <summary>The game's window is in front: the layout's keys are the pad's only then.</summary>
        public bool GameInFront
        {
            get => this.gameInFront;
            set
            {
                if (this.gameInFront != value)
                {
                    this.gameInFront = value;
                    if (!value)
                    {
                        this.ReleaseAll();
                    }
                }
            }
        }

        /// <summary>A text field has the focus: typing is the game's own, so no key is taken.</summary>
        public bool TextInput
        {
            get => this.textInput;
            set
            {
                if (this.textInput != value)
                {
                    this.textInput = value;
                    if (value)
                    {
                        this.ReleaseAll();
                    }
                }
            }
        }

        public bool Enabled => this.enabled;

        /// <summary>Whether the pad and the hook run.</summary>
        public bool Running => this.thread != null && !this.disposed;

        /// <summary>Connects the virtual pad and starts the hook; false (with the reason) when the driver is missing.</summary>
        public bool Start(out string? fault)
        {
            fault = null;
            if (this.Running)
            {
                return true;
            }

            try
            {
                this.client = new ViGEmClient();
                this.pad = this.client.CreateXbox360Controller();
                this.pad.AutoSubmitReport = false;
                this.pad.Connect();
            }
            catch (Exception error)
            {
                fault = error.Message;
                this.pad = null;
                this.client?.Dispose();
                this.client = null;
                return false;
            }

            lock (this.gate)
            {
                this.Submit();
            }

            using var ready = new ManualResetEventSlim(false);
            this.thread = new Thread(() => this.Loop(ready)) { IsBackground = true, Name = "Poe2Access keyboard hook" };
            this.thread.Start();
            ready.Wait(2000);
            if (this.hook == IntPtr.Zero)
            {
                fault = "the keyboard hook could not be set";
                this.Stop();
                return false;
            }

            this.log($"Keyboard pad on: {this.map.Count} keys, the virtual Xbox 360 pad is connected");
            return true;
        }

        /// <summary>The next thing the hook saw, in order; false when there is none.</summary>
        public bool TryTake(out KeyboardEvent keyboardEvent) => this.events.TryDequeue(out keyboardEvent);

        public void Stop()
        {
            var id = this.threadId;
            if (id != 0)
            {
                PostThreadMessage(id, WmQuit, UIntPtr.Zero, IntPtr.Zero);
            }

            this.thread?.Join(1000);
            this.thread = null;
            this.threadId = 0;
            lock (this.gate)
            {
                this.down.Clear();
                this.swallowed.Clear();
                try
                {
                    this.pad?.Disconnect();
                }
                catch (Exception error)
                {
                    this.log($"Keyboard pad: disconnect failed: {error.Message}");
                }

                this.pad = null;
                this.client?.Dispose();
                this.client = null;
            }
        }

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.disposed = true;
                this.Stop();
            }
        }

        private void Loop(ManualResetEventSlim ready)
        {
            this.threadId = GetCurrentThreadId();
            this.callback = this.Proc;
            this.hook = SetWindowsHookEx(WhKeyboardLl, this.callback, GetModuleHandle(null), 0);
            ready.Set();
            if (this.hook == IntPtr.Zero)
            {
                return;
            }

            while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0)
            {
            }

            UnhookWindowsHookEx(this.hook);
            this.hook = IntPtr.Zero;
        }

        private IntPtr Proc(int code, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (code >= 0 && this.Handle((int)wParam, Marshal.PtrToStructure<KeyEvent>(lParam)))
                {
                    return 1;
                }
            }
            catch (Exception error)
            {
                this.log($"Keyboard hook: {error.Message}");
            }

            return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
        }

        /// <summary>Whether the key is swallowed.</summary>
        private bool Handle(int message, KeyEvent key)
        {
            var isDown = message is WmKeyDown or WmSysKeyDown;
            var isUp = message is WmKeyUp or WmSysKeyUp;
            if ((key.Flags & InjectedFlag) != 0 || !(isDown || isUp))
            {
                return false; // keys other programs send (a screen reader's, a macro's) are left alone
            }

            lock (this.gate)
            {
                this.map.TryGetValue(key.VirtualKey, out var action);
                var mapped = this.map.ContainsKey(key.VirtualKey);
                if (isUp)
                {
                    if (mapped && action == KeyboardAction.Toggle)
                    {
                        this.togglePassedThrough = false;
                    }

                    // Taken going down, taken going up; one the game saw go down must see it come up.
                    if (!this.swallowed.Remove(key.VirtualKey))
                    {
                        return false;
                    }

                    if (mapped && !KeyboardLayout.IsGesture(action) && action != KeyboardAction.Toggle)
                    {
                        this.down.Remove(action);
                        this.Submit();
                    }

                    return true;
                }

                if (mapped && action == KeyboardAction.Toggle)
                {
                    // Keep repeats with the original recipient even if a modifier or focus changes.
                    if (this.swallowed.Contains(key.VirtualKey))
                    {
                        return true;
                    }

                    if (this.togglePassedThrough || !this.gameInFront || !KeyboardLayout.CanToggle(
                        KeyState.IsKeyPressed(VK.CONTROL), KeyState.IsKeyPressed(VK.SHIFT), KeyState.IsKeyPressed(VK.MENU), this.textInput))
                    {
                        this.togglePassedThrough = true;
                        return false;
                    }

                    this.swallowed.Add(key.VirtualKey);
                    this.enabled = !this.enabled;
                    if (!this.enabled)
                    {
                        this.ReleaseKeys();
                    }

                    this.events.Enqueue(new KeyboardEvent(null, this.enabled));
                    return true;
                }

                if (!mapped || !this.gameInFront || !this.enabled || this.textInput)
                {
                    return false;
                }

                var first = this.swallowed.Add(key.VirtualKey);
                if (KeyboardLayout.IsGesture(action))
                {
                    if (first)
                    {
                        this.events.Enqueue(new KeyboardEvent(KeyboardLayout.ToGesture(action), null)); // once a press, not on each repeat
                    }
                }
                else if (this.down.Add(action))
                {
                    this.Submit();
                }

                return true;
            }
        }

        /// <summary>Lets go of every pad button: the game left the front, a text field opened, or the switch went off.</summary>
        private void ReleaseAll()
        {
            lock (this.gate)
            {
                this.ReleaseKeys();
            }
        }

        private void ReleaseKeys()
        {
            if (this.down.Count > 0)
            {
                this.down.Clear();
                this.Submit();
            }

            // The keys still held stay swallowed until they come up, so none is left half-pressed in the game.
        }

        private static readonly (KeyboardAction Action, Xbox360Button Button)[] Buttons =
        {
            (KeyboardAction.A, Xbox360Button.A),
            (KeyboardAction.B, Xbox360Button.B),
            (KeyboardAction.X, Xbox360Button.X),
            (KeyboardAction.Y, Xbox360Button.Y),
            (KeyboardAction.LeftShoulder, Xbox360Button.LeftShoulder),
            (KeyboardAction.RightShoulder, Xbox360Button.RightShoulder),
            (KeyboardAction.LeftThumb, Xbox360Button.LeftThumb),
            (KeyboardAction.RightThumb, Xbox360Button.RightThumb),
            (KeyboardAction.Start, Xbox360Button.Start),
            (KeyboardAction.Back, Xbox360Button.Back),
            (KeyboardAction.DPadUp, Xbox360Button.Up),
            (KeyboardAction.DPadDown, Xbox360Button.Down),
            (KeyboardAction.DPadLeft, Xbox360Button.Left),
            (KeyboardAction.DPadRight, Xbox360Button.Right),
        };

        /// <summary>Sends the keys held now as the pad's whole state. Under <see cref="gate"/>.</summary>
        private void Submit()
        {
            var pad = this.pad;
            if (pad == null)
            {
                return;
            }

            foreach (var (action, button) in Buttons)
            {
                pad.SetButtonState(button, this.down.Contains(action));
            }

            pad.SetSliderValue(Xbox360Slider.LeftTrigger, (byte)(this.down.Contains(KeyboardAction.LeftTrigger) ? 255 : 0));
            pad.SetSliderValue(Xbox360Slider.RightTrigger, (byte)(this.down.Contains(KeyboardAction.RightTrigger) ? 255 : 0));
            var left = KeyboardLayout.Stick(this.down.Contains(KeyboardAction.LeftStickUp), this.down.Contains(KeyboardAction.LeftStickDown),
                this.down.Contains(KeyboardAction.LeftStickLeft), this.down.Contains(KeyboardAction.LeftStickRight));
            var right = KeyboardLayout.Stick(this.down.Contains(KeyboardAction.RightStickUp), this.down.Contains(KeyboardAction.RightStickDown),
                this.down.Contains(KeyboardAction.RightStickLeft), this.down.Contains(KeyboardAction.RightStickRight));
            pad.SetAxisValue(Xbox360Axis.LeftThumbX, left.X);
            pad.SetAxisValue(Xbox360Axis.LeftThumbY, left.Y);
            pad.SetAxisValue(Xbox360Axis.RightThumbX, right.X);
            pad.SetAxisValue(Xbox360Axis.RightThumbY, right.Y);
            pad.SubmitReport();
        }
    }
}
