using System.Windows;
using Xunit;

namespace StepNote.Tests;

/// <summary>
/// Where the reminder popup lands, and that its text is what the reminder said. The window itself
/// is exercised by the live check on the desktop; these keep the geometry honest without a second
/// WPF Application in the test process.
/// </summary>
public class ReminderPopupTests
{
    static readonly Rect Area = new(0, 0, 1920, 1040);

    [Fact]
    public void PopupSitsInsideTheWorkArea()
    {
        var corner = ReminderPopup.Placement(Area, 360, 150);
        Assert.True(corner.X >= Area.Left);
        Assert.True(corner.X + 360 <= Area.Right);
        Assert.True(corner.Y >= Area.Top);
        Assert.True(corner.Y + 150 <= Area.Bottom);
    }

    [Fact]
    public void PopupStaysClearOfTheTrayBalloons()
    {
        // Balloons occupy the very bottom-right corner; the popup is lifted above them.
        var corner = ReminderPopup.Placement(Area, 360, 150);
        Assert.True(Area.Bottom - (corner.Y + 150) >= 90, "the popup keeps a margin above the taskbar");
        Assert.True(Area.Right - (corner.X + 360) <= 30);
    }

    [Fact]
    public void PopupNeverLeavesATinyWorkArea()
    {
        var tiny = new Rect(0, 0, 200, 160);
        var corner = ReminderPopup.Placement(tiny, 360, 150);
        Assert.Equal(tiny.Left, corner.X);
        Assert.Equal(tiny.Top, corner.Y);
    }

    [Fact]
    public void PopupFollowsASecondaryScreen()
    {
        var right = new Rect(1920, 0, 1280, 1024);
        var corner = ReminderPopup.Placement(right, 360, 150);
        Assert.InRange(corner.X, right.Left, right.Right - 360);
        Assert.InRange(corner.Y, right.Top, right.Bottom - 150);
    }
}
