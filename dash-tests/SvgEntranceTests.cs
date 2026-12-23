using Xunit;

namespace TizenNotifier
{
    public class SvgEntranceTests
    {
        [Fact]
        public void RepeatedPanelEventsCannotStandInForTheIcon()
        {
            var gate = new SvgEntrance();
            var panel = gate.Track();
            var icon = gate.Track();
            Assert.True(gate.Begin(false));
            panel();
            panel();
            Assert.True(gate.Waiting(25));
            icon();
            Assert.False(gate.Waiting(26));
            Assert.Equal(2, gate.Ready);
        }

        [Fact]
        public void MissingResourceCannotBlockTheNotification()
        {
            var gate = new SvgEntrance();
            gate.Track();
            Assert.True(gate.Begin(false));
            Assert.True(gate.Waiting(349));
            Assert.False(gate.Waiting(350));
        }

        [Fact]
        public void NoDelayForButtonsTextOrAlreadyLoadedImages()
        {
            Assert.False(new SvgEntrance().Begin(false));
            var buttons = new SvgEntrance();
            buttons.Track();
            Assert.False(buttons.Begin(true));
            var cached = new SvgEntrance();
            var ready = cached.Track();
            ready();
            Assert.False(cached.Begin(false));
        }

        [Fact]
        public void UpdatesAndLateEventsDoNotExtendOrReleaseAnotherEntrance()
        {
            var previous = new SvgEntrance();
            var late = previous.Track();
            previous.Begin(false);
            Assert.Null(previous.Track());
            var next = new SvgEntrance();
            next.Track();
            next.Begin(false);
            late();
            Assert.True(next.Waiting(10));
        }
    }
}
