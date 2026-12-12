namespace Poe2Accessibility.Services
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    ///     Puts plain text in the Windows clipboard (Win32: no window or STA thread needed). Used for the web link the account
    ///     window shows (1.0), which a blind player cannot copy off the screen.
    /// </summary>
    public static class ClipboardText
    {
        private const uint UnicodeText = 13; // CF_UNICODETEXT
        private const uint Moveable = 0x0002; // GMEM_MOVEABLE

        /// <summary>The clipboard may be held by another program for a moment: tries a few times.</summary>
        private const int Attempts = 5;

        public static bool TrySet(string text, PluginLog? log = null)
        {
            for (var attempt = 0; attempt < Attempts; attempt++)
            {
                if (OpenClipboard(IntPtr.Zero))
                {
                    try
                    {
                        return Put(text);
                    }
                    finally
                    {
                        CloseClipboard();
                    }
                }

                System.Threading.Thread.Sleep(20);
            }

            log?.Info("Clipboard: could not open it");
            return false;
        }

        private static bool Put(string text)
        {
            if (!EmptyClipboard())
            {
                return false;
            }

            var bytes = (text.Length + 1) * sizeof(char);
            var memory = GlobalAlloc(Moveable, (UIntPtr)bytes);
            if (memory == IntPtr.Zero)
            {
                return false;
            }

            var target = GlobalLock(memory);
            if (target == IntPtr.Zero)
            {
                GlobalFree(memory);
                return false;
            }

            Marshal.Copy(text.ToCharArray(), 0, target, text.Length);
            Marshal.WriteInt16(target, text.Length * sizeof(char), 0);
            GlobalUnlock(memory);
            if (SetClipboardData(UnicodeText, memory) == IntPtr.Zero)
            {
                GlobalFree(memory); // still ours: the clipboard did not take it
                return false;
            }

            return true;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool OpenClipboard(IntPtr owner);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool CloseClipboard();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool EmptyClipboard();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetClipboardData(uint format, IntPtr memory);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GlobalLock(IntPtr memory);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalUnlock(IntPtr memory);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GlobalFree(IntPtr memory);
    }
}
