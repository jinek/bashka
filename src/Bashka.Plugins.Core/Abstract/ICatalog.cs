using System.ComponentModel;
using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Scoping;

namespace Bashka.Plugins.Core.Abstract;

public interface ICatalog : ITypeKeyedObject, INotifyPropertyChanged
{
    const string RootCatalogKey = "root_catalog";

    /// <summary>
    ///     Path of the roots catalog with the roots of the drop-down
    /// </summary>
    const string RootsPath = "roots";

    const string DefeaultCatalogTypeKey = "default_catalog_type";
    const string SettingsCatalogKey = "settings_catalog";

    const string NameMetadataKey = "CatalogName";

    /// <summary>
    ///     How many children of a catalog are listed in roots: 0 lists the catalog itself by its name, negative hides it
    /// </summary>
    const string RootsCountMetadataKey = "CatalogRootsCount";

    CatalogPath? CurrentPath { get; }

    /// <summary>
    ///     How paths of this catalog are parsed from strings, like the saved locations
    /// </summary>
    PathStyle PathStyle => PathStyle.Posix;

    string Title { get; }
    IEnumerable<Entry> Children { get; }
    bool CanNavigateBack { get; }

    /// <summary>
    ///     When true multiple entries can be marked (Far manager style selection) in this catalog
    /// </summary>
    bool AllowsMultipleSelection => true;

    /// <summary>
    ///     A relative <paramref name="path" /> is combined with <see cref="CurrentPath" />, an empty one just refreshes
    /// </summary>
    Task NavigateAsync(CatalogPath path);

    Task<CatalogPath> ResolveCurrentPathAsync()
    {
        return Task.FromResult(CatalogPath.Empty);
    }

    Task NavigateBack();
}