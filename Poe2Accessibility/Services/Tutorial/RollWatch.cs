namespace Poe2Accessibility.Services
{
    using System;
    using System.Runtime.InteropServices;
    using GameOffsets.Objects.Components;
    using GameReader.RemoteObjects.Components;
    using GameReader.Utils;

    /// <summary>
    ///     The followed player's dodge roll, from its animation's name as <see cref="ShieldWatch"/> reads it (Actor +0x8B0); with
    ///     the trace on (dev command <c>rolltrace</c>) each change of the animation and of the action's type id (the action at
    ///     Actor +0x238, its type at +0x120, as <see cref="AttackReader"/> reads them) is logged for the live check
    ///     (docs/research/dodge-roll.md §4).
    /// </summary>
    public sealed class RollWatch
    {
        private static readonly int ActionOffset = (int)Marshal.OffsetOf<ActorOffset>(nameof(ActorOffset.CurrentActionPtr));

        private readonly HostMemoryReader memory;
        private readonly PluginLog log;
        private readonly RollStance stance = new();
        private (string? Animation, ushort Action) traced;

        public RollWatch(HostMemoryReader memory, PluginLog log)
        {
            this.memory = memory;
            this.log = log;
        }

        /// <summary>When the last roll began (Environment.TickCount64), 0 before any.</summary>
        public long RolledAt { get; private set; }

        public bool Trace { get; set; }

        /// <summary>Per frame; true on the frame a roll begins.</summary>
        public bool Tick(bool playing)
        {
            if (!playing || !Seats.Followed.TryGetComponent<Actor>(out var actor))
            {
                this.stance.Reset();
                return false;
            }

            var animation = AnimationNames.Of(actor.Animation);
            if (this.Trace)
            {
                this.TraceChange(animation, actor.Address);
            }

            if (!this.stance.Update(animation))
            {
                return false;
            }

            this.RolledAt = Environment.TickCount64;
            return true;
        }

        public void Reset() => this.stance.Reset();

        private void TraceChange(string? animation, IntPtr actor)
        {
            var action = (ushort)0;
            if (this.memory.TryRead<IntPtr>(actor + HostStructs.Follow<ActorOffset>(ActionOffset), out var pointer) && pointer != IntPtr.Zero &&
                this.memory.IsValidAddress(pointer) && this.memory.TryRead<ActorActionOffsets>(pointer, out var read))
            {
                action = read.ActionTypeId;
            }

            if ((animation, action) != this.traced)
            {
                this.traced = (animation, action);
                this.log.Info($"Roll trace: animation {animation ?? "?"}, action 0x{action:X4}{(action == AttackClock.ActionId("DodgeRoll") ? " (DodgeRoll)" : string.Empty)}");
            }
        }
    }
}
