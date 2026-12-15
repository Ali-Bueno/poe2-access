namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>Says when the companion who works the area's objects is left out of reach (<see cref="EscortWorks"/>).</summary>
    public sealed class EscortNarrator
    {
        private const int PollMs = 500;

        private readonly EntityCatalog catalog;
        private readonly IAccessibilityOutputService output;
        private long lastPoll;

        public EscortNarrator(EntityCatalog catalog, IAccessibilityOutputService output)
        {
            this.catalog = catalog;
            this.output = output;
        }

        /// <summary>Per frame while playing.</summary>
        public void Tick(bool playing)
        {
            var now = Environment.TickCount64;
            if (!playing || now - this.lastPoll < PollMs)
            {
                return;
            }

            this.lastPoll = now;
            // Only while something is left for her to work: after the last one she is no longer led.
            if (!this.catalog.EscortWorkLeft || this.catalog.EscortWorker() is not { } worker ||
                this.catalog.DistanceTo(worker) is not { } away || !this.catalog.EscortParted(away))
            {
                return;
            }

            this.output.Say(SpeechKind.Quest, Announcements.EscortParted(this.catalog.Describe(worker)));
        }
    }
}
