using System.Reflection;
using Autofac;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Bashka.Launcher;
using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Configuration;
using Bashka.Plugins.Core.Orthodox;
using Consolonia;
using Consolonia.Core.Drawing.PixelBufferImplementation;
using Consolonia.Core.Infrastructure;
using Consolonia.NUnit;
using NUnit.Framework.Interfaces;

namespace Bashka.Tests.Helpers;

[StopRenderTimerAfterTest]
public abstract class BashkaAppTestBase() : ConsoloniaAppTestBase<App>(new PixelBufferSize(140, 40))
{
    private object? _renderTimer;

    protected static IPanel LeftPanel => MainWindow.Scope.Resolve<OrthodoxCommander>().LeftPanel!;

    protected override AppBuilder CreateAppBuilder()
    {
        // panel locations are restored from the state, every test starts from the default ones
        if (File.Exists(Settings.StateFilePath)) File.Delete(Settings.StateFilePath);
        if (!DrawsBitmaps) return base.CreateAppBuilder();

        // as in DevelopmentHost, Skia must precede Consolonia to become its fallback for bitmaps
        return AppBuilder.Configure<App>()
            .UseSkia()
            .UseConsole(UITest)
            .UseConsolonia()
            .UseConsoleColorMode(new RgbConsoleColorMode())
            .With<IPlatformSettings>(new ConsoloniaPlatformSettings { UnsafeInput = false, UnsafeRendering = false })
            .LogToException();
    }

    protected virtual bool DrawsBitmaps => false;

    protected static bool HasColor(PixelBuffer buffer, Color color)
    {
        return Enumerable.Range(0, buffer.Width).Any(x => Enumerable.Range(0, buffer.Height).Any(y =>
            buffer[(ushort)x, (ushort)y] is var pixel &&
            (pixel.Background.Color == color || pixel.Foreground.Color == color)));
    }

    /// <summary>
    ///     Checks the model, as visible roots depend on directories of the machine
    /// </summary>
    protected async Task ShowLeftRoots()
    {
        await UITest.KeyInput(Key.F1, RawInputModifiers.Alt);
        await UITest.WaitBuffer(
            _ => LeftPanel.IsRootsVisible && LeftPanel.Roots.Any(entry => entry.Name == "everything"),
            "Roots of the left panel are not shown");
    }

    protected async Task HideRoots()
    {
        await UITest.KeyInput(Key.Escape);
        await UITest.WaitBuffer(_ => !LeftPanel.IsRootsVisible, "Roots of the left panel are not hidden");
    }

    protected async Task QuickSearchAndSelect(string pattern)
    {
        await UITest.KeyInput(Key.F, RawInputModifiers.Control);
        await UITest.StringInput(pattern);
        await UITest.KeyInput(Key.Escape);
    }

    protected async Task QuickSearchAndOpen(string pattern)
    {
        await QuickSearchAndSelect(pattern);
        await UITest.KeyInput(Key.Enter);
    }

    [SetUp]
    public async Task CaptureRenderTimer()
    {
        _renderTimer = await Dispatcher.UIThread.InvokeAsync(() =>
        {
            object locator = typeof(AvaloniaLocator).GetProperty("Current")!.GetValue(null)!;
            Type timerType = typeof(AvaloniaLocator).Assembly.GetType("Avalonia.Rendering.IRenderTimer", true)!;
            return locator.GetType().GetMethod("GetService", [typeof(Type)])!.Invoke(locator, [timerType])!;
        });
    }

    // Avalonia never removes compositors from the render loop, so the render timer thread of a finished app
    // keeps ticking and touches Dispatcher.UIThread, claiming it after the next test resets the dispatcher.
    // It is stopped after Consolonia's teardown, because closing windows waits for the render loop.
    private void StopRenderTimer()
    {
        if (_renderTimer is not { } timer) return;
        _renderTimer = null;

        PropertyInfo tick = timer.GetType().GetProperty("Tick")!;
        using var lastTickFinished = new ManualResetEventSlim();
        tick.SetValue(timer, (Action<TimeSpan>)(_ =>
        {
            tick.SetValue(timer, null);
            // ReSharper disable once AccessToDisposedClosure Let it fail if needed
            lastTickFinished.Set();
        }));
        if (!lastTickFinished.Wait(TimeSpan.FromSeconds(5)))
            throw new TimeoutException("Render timer of the finished app did not stop.");
    }

    /// <summary>
    ///     todo: Vibe-coded, remove this in some time
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    private sealed class StopRenderTimerAfterTestAttribute : Attribute, ITestAction
    {
        public ActionTargets Targets => ActionTargets.Test;

        public void BeforeTest(ITest test)
        {
        }

        public void AfterTest(ITest test)
        {
            (test.Fixture as BashkaAppTestBase)?.StopRenderTimer();
        }
    }
}