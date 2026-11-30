using Bashka.Helpers;

namespace Bashka.Plugins.Core.Abstract;

public static class CatalogExtensions
{
    public static Task ReloadAsync(this ICatalog catalog)
    {
        return catalog.NavigateAsync(CatalogPath.Empty);
    }
}
