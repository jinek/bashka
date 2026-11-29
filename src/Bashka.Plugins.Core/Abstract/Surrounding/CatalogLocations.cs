using System.ComponentModel;

namespace Bashka.Plugins.Core.Abstract.Surrounding;

/// <summary>
///     Last location of each catalog shown in a panel, the most recent first
/// </summary>
public sealed class CatalogLocations : INotifyPropertyChanged
{
    public IReadOnlyList<(ICatalog Catalog, IShellConnection ShellConnection, string Path)> Recent
    {
        get;
        private set;
    } = [];

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Update(ICatalog catalog, IShellConnection shellConnection, string path)
    {
        if (Recent.Any(location => location.Catalog == catalog && location.Path == path)) 
            return;

        Recent =
        [
            (catalog, shellConnection, path),
            .. Recent.Where(location => location.Catalog != catalog)
        ];
    }
}
