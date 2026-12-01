using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Bashka.Launcher;
using Bashka.Tests.Helpers;
using Consolonia;
using Consolonia.Core.Infrastructure;
using Consolonia.Core.Drawing.PixelBufferImplementation;

namespace Bashka.Tests.E2E;

[TestFixture]
public class ImageViewerTests : BashkaAppTestBase
{
    protected override AppBuilder CreateAppBuilder()
    {
        base.CreateAppBuilder();
        return AppBuilder.Configure<App>()
            .UseSkia()
            .UseConsole(UITest)
            .UseConsolonia()
            .UseConsoleColorMode(new RgbConsoleColorMode())
            .With<IPlatformSettings>(new ConsoloniaPlatformSettings { UnsafeInput = false, UnsafeRendering = false })
            .LogToException();
    }

    [Test]
    public async Task ImagesAreViewedAndShifted()
    {
        await UITest.WaitNoText("Processing");
        await QuickSearchAndOpen("ImageSandbox");
        await UITest.KeyInput(Key.F3, RawInputModifiers.Control);
        await QuickSearchAndSelect("red.png");
        await UITest.KeyInput(Key.F3);
        await UITest.WaitText(" red.png ═");
        await UITest.WaitBuffer(buffer => HasColor(buffer, Colors.Red), "Image is not drawn");

        // notes.txt sorted in between is not an image, so it is skipped
        await UITest.KeyInput(Key.Left);
        await UITest.WaitText(" blue.png ═");
        await UITest.WaitBuffer(buffer => HasColor(buffer, Colors.Blue) && !HasColor(buffer, Colors.Red),
            "Previous image is not drawn");

        // there is nothing before the first image
        await UITest.KeyInput(Key.Left);
        await UITest.WaitText(" blue.png ═");

        await UITest.KeyInput(Key.Right);
        await UITest.WaitText(" red.png ═");
        await UITest.WaitBuffer(buffer => HasColor(buffer, Colors.Red) && !HasColor(buffer, Colors.Blue),
            "Next image is not drawn");

        await UITest.KeyInput(Key.Left);
        await UITest.WaitText(" blue.png ═");
        await UITest.KeyInput(Key.Escape);
        await UITest.WaitNoText(" blue.png ═");
        await UITest.WaitBuffer(_ => LeftPanel.SelectedEntry?.Name == "blue.png",
            "Panel does not point to the last viewed image");
    }

    private static bool HasColor(PixelBuffer buffer, Color color)
    {
        return Enumerable.Range(0, buffer.Width).Any(x => Enumerable.Range(0, buffer.Height).Any(y =>
            buffer[(ushort)x, (ushort)y] is var pixel &&
            (pixel.Background.Color == color || pixel.Foreground.Color == color)));
    }
}
