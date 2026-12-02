using Bashka.Plugins.Core.Abstract;

namespace Bashka.Plugins.AudioPlayer;

public sealed class PluginVisualExtension : VisualExtension
{
    protected override IEnumerable<string> ResourceUris =>
    [
        "avares://Bashka.Plugins.AudioPlayer/AudioPlayerDialogContent.axaml"
    ];
}
