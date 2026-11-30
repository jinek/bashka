using Bashka.Plugins.Core.Scoping;

namespace Bashka.Plugins.Core.Abstract.Surrounding;

/// <summary>
///     Last location of each panel, the most recent first
/// </summary>
public sealed class RecentLocations : BaseObject
{
    public IReadOnlyList<(IPanel Panel, ICatalog Catalog, string Path)> Recent { get; private set; } = [];

    public void Update(IPanel panel, ICatalog catalog, string path)
    {
        if (Recent.Contains((panel, catalog, path)))
            return;

        Recent = [(panel, catalog, path), .. Recent.Where(location => location.Panel != panel)];
    }
}