#if TIZEN55 || PANEL_TESTS
using System;

namespace TizenNotifier
{
    // One instance per entrance. ResourceReady callbacks retain no views or notes.
    internal sealed class SvgEntrance
    {
        private bool collecting = true;
        public int Total { get; private set; }
        public int Ready { get; private set; }
        public double Duration { get; set; }

        public Action Track()
        {
            if (!collecting) return null;
            Total++;
            bool counted = false;
            return () =>
            {
                if (counted) return;
                counted = true;
                Ready++;
            };
        }

        public bool Begin(bool interactive)
        {
            collecting = false;
            return !interactive && Ready < Total;
        }

        public bool Waiting(long elapsedMs) => Ready < Total && elapsedMs < 350;
    }
}
#endif
