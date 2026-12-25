namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using GameReader.Utils;

    /// <summary>What a key of the keyboard layout does: a button or axis of the virtual pad, a mod gesture, or the switch.</summary>
    public enum KeyboardAction
    {
        // The virtual pad's buttons.
        A,
        B,
        X,
        Y,
        LeftShoulder,
        RightShoulder,
        LeftThumb,
        RightThumb,
        Start,
        Back,
        DPadUp,
        DPadDown,
        DPadLeft,
        DPadRight,

        // The triggers, whole.
        LeftTrigger,
        RightTrigger,

        // The sticks, one direction a key; opposite keys cancel and a diagonal is as long as a straight push.
        LeftStickUp,
        LeftStickDown,
        LeftStickLeft,
        LeftStickRight,
        RightStickUp,
        RightStickDown,
        RightStickLeft,
        RightStickRight,

        // The mod button's gestures, direct (what L3 does, without the timing): the game never sees these keys.
        Tap,
        DoubleTap,
        Hold,
        LongHold,
        StickClick,
        FlickUp,
        FlickDown,
        FlickLeft,
        FlickRight,

        /// <summary>Turns the keyboard pad on and off.</summary>
        Toggle,
    }

    /// <summary>
    ///     Which key does what. The defaults are the Poe2Keyboard layout (WASD and the navigation block for the sticks) plus
    ///     direct keys for the mod button's gestures; <c>KeyboardKeys</c> in settings.txt moves any of them by action name.
    ///     Pure: the hook and the tests both take their map from here.
    /// </summary>
    public static class KeyboardLayout
    {
        /// <summary>The default key of each action (Win32 virtual keys).</summary>
        public static readonly IReadOnlyDictionary<KeyboardAction, VK> Defaults = new Dictionary<KeyboardAction, VK>
        {
            [KeyboardAction.A] = VK.RETURN,
            [KeyboardAction.B] = (VK)'Q',
            [KeyboardAction.X] = (VK)'E',
            [KeyboardAction.Y] = (VK)'R',
            [KeyboardAction.LeftShoulder] = VK.TAB,
            [KeyboardAction.RightShoulder] = (VK)'T',
            [KeyboardAction.LeftThumb] = (VK)'G',
            [KeyboardAction.RightThumb] = (VK)'H',
            [KeyboardAction.Start] = VK.ESCAPE,
            [KeyboardAction.Back] = VK.BACK,
            [KeyboardAction.DPadUp] = VK.UP,
            [KeyboardAction.DPadDown] = VK.DOWN,
            [KeyboardAction.DPadLeft] = VK.LEFT,
            [KeyboardAction.DPadRight] = VK.RIGHT,
            [KeyboardAction.LeftTrigger] = (VK)'X',
            [KeyboardAction.RightTrigger] = (VK)'C',
            [KeyboardAction.LeftStickUp] = (VK)'W',
            [KeyboardAction.LeftStickDown] = (VK)'S',
            [KeyboardAction.LeftStickLeft] = (VK)'A',
            [KeyboardAction.LeftStickRight] = (VK)'D',
            [KeyboardAction.RightStickUp] = VK.PRIOR,
            [KeyboardAction.RightStickDown] = VK.NEXT,
            [KeyboardAction.RightStickLeft] = VK.HOME,
            [KeyboardAction.RightStickRight] = VK.END,
            [KeyboardAction.Tap] = VK.F1,
            [KeyboardAction.DoubleTap] = VK.F2,
            [KeyboardAction.Hold] = VK.F3,
            [KeyboardAction.LongHold] = VK.F4,
            [KeyboardAction.StickClick] = VK.F5,
            [KeyboardAction.FlickUp] = VK.NUMPAD8,
            [KeyboardAction.FlickDown] = VK.NUMPAD2,
            [KeyboardAction.FlickLeft] = VK.NUMPAD4,
            [KeyboardAction.FlickRight] = VK.NUMPAD6,
            [KeyboardAction.Toggle] = VK.DELETE,
        };

        public static bool CanToggle(bool control, bool shift, bool alt, bool typing) =>
            control && shift && !alt && !typing;

        /// <summary>
        ///     The key map: the defaults, each moved by an entry of <paramref name="overrides"/> (action name to key name, as in
        ///     settings.txt; "0" or "None" frees the action). A name or key that means nothing is skipped and listed in
        ///     <paramref name="problems"/>; a key two actions claim goes to the later one in the enum and the earlier loses it.
        /// </summary>
        public static Dictionary<uint, KeyboardAction> Build(IReadOnlyDictionary<string, string>? overrides, ICollection<string>? problems = null)
        {
            var keys = new Dictionary<KeyboardAction, uint>();
            foreach (var (action, key) in Defaults)
            {
                keys[action] = (uint)key;
            }

            if (overrides != null)
            {
                foreach (var (name, keyName) in overrides)
                {
                    if (!Enum.TryParse<KeyboardAction>(name, true, out var action) || !Enum.IsDefined(action))
                    {
                        problems?.Add($"unknown action '{name}'");
                    }
                    else if (keyName is "0" or "None" or "")
                    {
                        keys.Remove(action);
                    }
                    else if (KeyOf(keyName) is { } key)
                    {
                        keys[action] = key;
                    }
                    else
                    {
                        problems?.Add($"unknown key '{keyName}' for {name}");
                    }
                }
            }

            var map = new Dictionary<uint, KeyboardAction>();
            foreach (var action in Enum.GetValues<KeyboardAction>())
            {
                if (keys.TryGetValue(action, out var key))
                {
                    map[key] = action;
                }
            }

            return map;
        }

        /// <summary>A key from its name in settings.txt: one letter or digit as typed ("R", "5"), else a <see cref="VK"/> name ("RETURN", "F9"); null when it is neither.</summary>
        public static uint? KeyOf(string name)
        {
            name = name.Trim();
            if (name.Length == 1 && char.IsAsciiLetterOrDigit(name[0]))
            {
                return char.ToUpperInvariant(name[0]); // the virtual key of a letter or digit is its capital's code
            }

            return Enum.TryParse<VK>(name, true, out var key) && key != 0 && !int.TryParse(name, out _) ? (uint)key : null;
        }

        public static bool IsGesture(KeyboardAction action) => action is >= KeyboardAction.Tap and <= KeyboardAction.FlickRight;

        /// <summary>The mod gesture of a gesture action.</summary>
        public static PadGesture ToGesture(KeyboardAction action) => action switch
        {
            KeyboardAction.Tap => PadGesture.Tap,
            KeyboardAction.DoubleTap => PadGesture.DoubleTap,
            KeyboardAction.Hold => PadGesture.Hold,
            KeyboardAction.LongHold => PadGesture.LongHold,
            KeyboardAction.StickClick => PadGesture.StickClick,
            KeyboardAction.FlickUp => PadGesture.FlickUp,
            KeyboardAction.FlickDown => PadGesture.FlickDown,
            KeyboardAction.FlickLeft => PadGesture.FlickLeft,
            KeyboardAction.FlickRight => PadGesture.FlickRight,
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, "not a gesture"),
        };

        /// <summary>
        ///     A stick from its four keys: opposite keys cancel, and the push is one unit long whatever the direction (a diagonal
        ///     is not faster). Up and right are positive, as the pad's report has them.
        /// </summary>
        public static (short X, short Y) Stick(bool up, bool down, bool left, bool right)
        {
            int x = (right ? 1 : 0) - (left ? 1 : 0);
            int y = (up ? 1 : 0) - (down ? 1 : 0);
            var length = Math.Sqrt((x * x) + (y * y));
            var scale = length > 0 ? short.MaxValue / length : 0;
            return ((short)(x * scale), (short)(y * scale));
        }
    }
}
