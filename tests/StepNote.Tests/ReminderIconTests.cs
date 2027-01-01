using System.Windows.Media;
using System.Windows.Media.Imaging;
using Xunit;

namespace StepNote.Tests;

/// <summary>
/// The reminder header shows the StepNote icon rather than a placeholder. These pin that the icon
/// can actually be decoded, which is what a screenshot alone failed to prove.
/// </summary>
public class ReminderIconTests
{
    [Fact]
    public void TheReminderHeaderCanLoadTheProgramIcon()
    {
        var source = ReminderPopup.MarkSource();
        Assert.NotNull(source);
        Assert.True(source!.PixelWidth > 0 && source.PixelHeight > 0);
        Assert.InRange(source.PixelWidth, 16, 256);
        Assert.InRange(source.PixelHeight, 16, 256);
    }

    [Fact]
    public void TheIconIsNotASingleFlatColour()
    {
        // A mark that decodes to one colour is an empty placeholder, which is what the "!" badge
        // looked like in review.
        var source = ReminderPopup.MarkSource();
        Assert.NotNull(source);
        var converted = new FormatConvertedBitmap(source!, System.Windows.Media.PixelFormats.Bgra32, null, 0);
        int stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        var colours = new HashSet<uint>();
        for (int i = 0; i + 3 < pixels.Length; i += 4)
            colours.Add((uint)(pixels[i] | pixels[i + 1] << 8 | pixels[i + 2] << 16 | pixels[i + 3] << 24));
        Assert.True(colours.Count > 3, "distinct colours in the icon: " + colours.Count);
    }

    [Fact]
    public void TheHeaderMarkIsTheIconNotAPlaceholder()
    {
        // Catches the regression where the header drew a hard-coded "!" badge: the mark must be an
        // Image carrying the decoded program icon. The values are read on the UI thread, because
        // WPF controls are owned by the thread that created them.
        string state = "";
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                if (System.Windows.Application.Current == null)
                    new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown };
                var mark = ReminderPopup.MarkForTest(26);
                var image = mark as System.Windows.Controls.Image;
                state = image == null ? "not-an-image:" + mark.GetType().Name
                    : image.Source == null ? "no-source"
                    : "image:" + image.Width.ToString("0") + ":" + image.Source.Width.ToString("0");
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure != null) throw failure;
        Assert.StartsWith("image:26:", state);
    }
}
