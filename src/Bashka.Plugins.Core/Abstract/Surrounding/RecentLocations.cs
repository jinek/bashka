using Bashka.Helpers;
using Bashka.Plugins.Core.Scoping;

namespace Bashka.Plugins.Core.Abstract.Surrounding;

/// <summary>
///     Last location of each panel, the most recent first
/// </summary>
public sealed class RecentLocations : BaseObject
{
    public IReadOnlyList<(IPanel Panel, ICatalog Catalog, CatalogPath Path)> Recent { get; private set; } = [];

    public void Update(IPanel panel, ICatalog catalog, CatalogPath path)
    {
        if (Recent.Contains((panel, catalog, path)))
            return;

        Recent = [(panel, catalog, path), .. Recent.Where(location => location.Panel != panel)];
    }
}