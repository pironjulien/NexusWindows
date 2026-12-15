namespace NexusWindows.Tests;

// look(window="screen") on a desktop that is not drawn. 15/12/2026: an active, unlocked RDP session whose client was not
// showing it (input desktop "Default", no foreground window) made the screen's BitBlt fail, and the capture answered
// "Desktop BitBlt failed", an engine error, where a locked session answers that the desktop is unavailable.
public class ScreenCaptureAvailabilityTests
{
    [Fact]
    public void A_desktop_that_is_not_drawn_is_unavailable_like_a_locked_one()
    {
        // A remote session, no foreground window or GDI's invalid-handle failure: nothing is drawn to capture.
        Assert.True(Capture.DesktopNotRendered(remoteSession: true, foreground: 0x1234, bitBltError: 0));
        Assert.True(Capture.DesktopNotRendered(remoteSession: false, foreground: 0, bitBltError: 0));
        Assert.True(Capture.DesktopNotRendered(remoteSession: false, foreground: 0x1234, bitBltError: 6));
        // On a local desktop that is drawn, a failed BitBlt stays an engine error, with its code.
        Assert.False(Capture.DesktopNotRendered(remoteSession: false, foreground: 0x1234, bitBltError: 8));
        // The same words as a locked session, which the three profiles' guard test accepts.
        Assert.Equal("Secure or unavailable input desktop: no screenshot taken", Capture.UnavailableDesktop);
    }
}
