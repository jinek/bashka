using System.Diagnostics;
using Autofac;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Bashka.Launcher;
using Bashka.Plugins.AudioPlayer;
using Bashka.Tests.Helpers;
using SoundFlow.Abstracts;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Backends.MiniAudio.Enums;

namespace Bashka.Tests.E2E;

[TestFixture]
public class AudioPlayerTests : BashkaAppTestBase
{
    protected override bool DrawsBitmaps => true;

    protected override AppBuilder CreateAppBuilder()
    {
        DevelopmentHost.PluginModule = new SilentPluginModule();
        return base.CreateAppBuilder();
    }

    [TearDown]
    public void RemovePlugin()
    {
        DevelopmentHost.PluginModule = null;
    }

    [Test]
    public async Task SoundIsPlayedAndPaused()
    {
        await OpenSandboxFile("melody.wav");
        await CheckTags();
        await CheckPlayback();
    }

    [Test]
    public async Task OggIsPlayed()
    {
        await OpenSandboxFile("melody.ogg");
        await UITest.WaitText(" melody.ogg ═");
        await UITest.WaitText("48 kHz · mono");
        await CheckPlayback();
    }

    [Test]
    public async Task Mp4IsPlayed()
    {
        await OpenSandboxFile("melody.mp4");
        await UITest.WaitText("Test Melody");
        await UITest.WaitText("Bashka Band");
        await UITest.WaitText("Cute Tunes");
        await UITest.WaitText("48 kHz · mono");
        await CheckPlayback();
    }

    /// <summary>
    ///     Entries of zip archives can't seek, the player still reads and replays them
    /// </summary>
    [Test]
    public async Task SoundIsPlayedFromArchive()
    {
        await UITest.WaitNoText("Processing");
        await QuickSearchAndOpen("AudioSandbox");
        await QuickSearchAndOpen("melody.zip");
        await QuickSearchAndSelect("melody.wav");
        await UITest.WaitText("3Play");
        await UITest.KeyInput(Key.F3);
        await CheckTags();
        await CheckPlayback();
    }

    private async Task OpenSandboxFile(string name)
    {
        await UITest.WaitNoText("Processing");
        await QuickSearchAndOpen("AudioSandbox");
        await QuickSearchAndSelect(name);
        await UITest.WaitText("3Play");
        await UITest.KeyInput(Key.F3);
    }

    private async Task CheckTags()
    {
        await UITest.WaitText("Test Melody");
        await UITest.WaitText("Bashka Band");
        await UITest.WaitText("Cute Tunes · 2026");
        await UITest.WaitText("Chiptune");
        await UITest.WaitText("8 kHz · mono");
        await UITest.WaitBuffer(buffer => HasColor(buffer, Colors.Red), "Cover art is not drawn");
    }

    private async Task CheckPlayback()
    {
        // the melody of 3 seconds is played at its own speed till the end
        await UITest.WaitText("❚❚ Pause");
        var playing = Stopwatch.StartNew();
        await UITest.WaitText(@"00:0[0-2] / 00:03");
        await UITest.WaitText("► Play");
        Assert.That(playing.Elapsed, Is.GreaterThan(TimeSpan.FromSeconds(2.5)), "The melody is played too fast");
        await UITest.WaitText("00:03 / 00:03");

        // it is started over, paused and resumed
        await UITest.KeyInput(Key.Enter);
        await UITest.WaitText("❚❚ Pause");
        await UITest.WaitText(@"00:0[0-2] / 00:03");
        await UITest.KeyInput(Key.Enter);
        await UITest.WaitText("► Play");
        await UITest.KeyInput(Key.Enter);
        await UITest.WaitText("❚❚ Pause");

        await UITest.KeyInput(Key.Escape);
        await UITest.WaitNoText(@"❚❚ Pause|► Play");
    }

    private sealed class SilentPluginModule : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.RegisterModule<PluginModule>();
            // native ma_backend_null; SoundFlow's MiniAudioBackend.Null (0) maps to WASAPI and fails on Linux
            builder.Register<AudioEngine>(_ => new MiniAudioEngine([(MiniAudioBackend)14])).ExternallyOwned();
        }
    }
}
