using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Scoping;
using Bashka.Plugins.Foundation.FileSystem;

namespace Bashka.Plugins.Foundation.ShellInteraction;

/// <summary>
///     SSH Connections
/// </summary>
public class ConnectionsCatalog : FileSystemCatalog
{
    public static readonly string ConnectionsDirectory = Path.Combine(BashkaHelpers.DataDirectory, "Connections");

    public ConnectionsCatalog(ICommandSelector commandSelector) : base(commandSelector)
    {
        Directory.CreateDirectory(ConnectionsDirectory);
    }

    [AutoWire(Key = IShellConnection.DefaultShellConnectionKey)]
    public override ShellSession ShellSession { get; internal set; } = null!;

    public override string Title => "Connections";

    public override bool CanNavigateBack => false;

    private CatalogPath ConnectionsDirectoryPath => CatalogPath.FromLocal(ConnectionsDirectory, PathStyle);

    public override Task<CatalogPath> ResolveCurrentPathAsync()
    {
        return Task.FromResult(ConnectionsDirectoryPath);
    }

    public override Task NavigateAsync(CatalogPath path)
    {
        return path.IsEmpty ? base.NavigateAsync(ConnectionsDirectoryPath) : throw new NotSupportedException();
    }

    public override Task NavigateBack()
    {
        throw new NotSupportedException();
    }

    protected override async Task<IEnumerable<Entry>> GetChildrenInternal()
    {
        IEnumerable<Entry> files = await base.GetChildrenInternal();
        return
        [
            new NewConnectionEntry(this), .. files.Select(ToConnectionEntry).OfType<SwitchConnectionEntry>()
        ];
    }

    private SwitchConnectionEntry? ToConnectionEntry(Entry entry)
    {
        if (entry is not FileEntry { IsDirectory: false } fileEntry ||
            !fileEntry.Name.EndsWith(".ini", StringComparison.OrdinalIgnoreCase))
            return null;

        SshConnectionSettings settings = SshConnectionSettings.Load(fileEntry.FullPath.ToString());
        return new SwitchConnectionEntry(fileEntry, this,
            () => new SshShellConnection(SshConnectionSettings.Load(fileEntry.FullPath.ToString()).ToConnectionInfo()),
            string.IsNullOrWhiteSpace(settings.Host) ? string.Empty : $"{settings.Host}:{settings.Port}");
    }
}