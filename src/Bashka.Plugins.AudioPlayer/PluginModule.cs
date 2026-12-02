using Autofac;
using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.FunctionKeys;
using Bashka.Plugins.Core.Scoping;
using Bashka.Plugins.Foundation.FileSystem;
using SoundFlow.Abstracts;
using SoundFlow.Backends.MiniAudio;

namespace Bashka.Plugins.AudioPlayer;

public sealed class PluginModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.FullRegister<PluginVisualExtension, VisualExtension>();
        builder.Register<AudioEngine>(_ => new MiniAudioEngine()).ExternallyOwned();
        builder.RegisterFCommand<PlayAudioCommand, IReadStreamCatalog>(FunctionPage.Default, FunctionKey.F3, "Play");
    }
}
