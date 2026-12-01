using Autofac.Features.AttributeFilters;
using Autofac.Features.Metadata;
using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Configuration;
using Bashka.Plugins.Core.Orthodox;
using Bashka.Plugins.Core.Scoping;
using Bashka.Plugins.Core.Worker.Schedulers;

namespace Bashka.Plugins.Core.Abstract.Surrounding;

public partial class RootsCatalog(
    Func<IEnumerable<Meta<ICatalog>>> catalogsFunction,
    [KeyFilter(ICatalog.DefeaultCatalogTypeKey)]
    ICatalog defaultCatalog,
    IUITaskFactory iuiTaskFactory,
    IShellConnection shellConnection,
    RootsSettings settings,
    OrthodoxCommanderSettings commanderSettings,
    OrthodoxCommanderState state) : PathCatalog, IRootsCatalog
{
    public const string FavoriteExtension = ".desktop";
    public const string FavoriteSection = "Desktop Entry";
    private const string EverythingPath = "everything";
    private const string UserFavoritesPath = "user favorites";

    public static readonly string UserFavoritesLocation = Path.Combine(BashkaHelpers.DataDirectory, "Favorites");

    private readonly UITaskFactory _iuiTaskFactory = (UITaskFactory)iuiTaskFactory;
    private (ICatalog Catalog, string Name, int RootsCount)[]? _catalogs;

    /// <summary>
    ///     Favorites and system directories are paths of the system Bashka runs on, a remote panel does not list them
    /// </summary>
    private bool IsOnDefaultConnection => LifetimeScope.IsDefaultShellConnection(shellConnection);

    //public override string Title => "Roots";

    protected override async Task<IEnumerable<Entry>> GetChildrenInternal()
    {
        if (_catalogs == null)
        {
            _catalogs = await _iuiTaskFactory.StartNew(() =>
            {
                return catalogsFunction()
                    .Where(meta => meta.Value.TypeKey != GetType().GetTypeKey())
                    .Select(meta => (meta.Value,
                        (string)RequiredMetadata(meta, ICatalog.NameMetadataKey),
                        (int)RequiredMetadata(meta, ICatalog.RootsCountMetadataKey)))
                    .ToArray();

                static object RequiredMetadata(Meta<ICatalog> meta, string key)
                {
                    return meta.Metadata[key] ?? throw new InvalidOperationException($"Metadata not set for {key}");
                }
            });

            Task[] tasks = await _iuiTaskFactory.StartNew(() =>
            {
                //todo: can be merged into one task
                return _catalogs.Where(catalog => catalog.RootsCount > 0)
                    .Select(catalog => catalog.Catalog.ReloadAsync())
                    .ToArray();
            });

            await Task.WhenAll((IEnumerable<Task>)tasks);
        }

        return CurrentPath!.Segments switch
        {
            [ICatalog.RootsPath] =>
            [
                .. MergeByPathAndCatalogType(GetFavoritesAndSystemDirectories()
                    .Concat(_catalogs.SelectMany(catalog => catalog.RootsCount switch
                    {
                        > 0 => catalog.Catalog.Children.Take(catalog.RootsCount),
                        0 => [ToRootEntry(CatalogPath.Empty, catalog.Name, catalog.Catalog)],
                        _ => []
                    }))),
                ToRootEntry((CatalogPath)EverythingPath, EverythingPath, this)
            ],
            [EverythingPath] =>
            [
                ToRootEntry((CatalogPath)UserFavoritesPath, UserFavoritesPath, this),
                .. _catalogs.Select(catalog => ToRootEntry(CatalogPath.Empty, catalog.Name, catalog.Catalog))
            ],
            [EverythingPath, UserFavoritesPath] => [.. GetUserFavorites()],
            _ => throw new InvalidPathException(CurrentPath)
        };
    }

    internal static IEnumerable<Entry> MergeByPathAndCatalogType(IEnumerable<Entry> entries)
    {
        return entries.GroupBy(entry => (entry.ParentCatalog.TypeKey, entry.Path))
            .Select(group => group.OfType<FavoriteEntry>().FirstOrDefault() ?? group.First());
    }

    /// <summary>
    ///     Roots opening in the default catalog: user favorites, then important directories,
    ///     an unlabeled one is named by its full path
    /// </summary>
    private IEnumerable<Entry> GetFavoritesAndSystemDirectories()
    {
        if (!IsOnDefaultConnection) yield break;

        foreach (FavoriteEntry favorite in GetUserFavorites())
            yield return favorite;

        foreach ((string path, string? label) in GetDeclaredImportantSystemDirectories())
        {
            if (!Directory.Exists(path)) continue;
            CatalogPath fullPath = CatalogPath.FromLocal(path, defaultCatalog.PathStyle);
            yield return ToRootEntry(fullPath, label ?? fullPath.ToString(), defaultCatalog);
        }
    }

    private IEnumerable<FavoriteEntry> GetUserFavorites()
    {
        if (!IsOnDefaultConnection || !Directory.Exists(UserFavoritesLocation)) yield break;

        foreach (string file in Directory.EnumerateFiles(UserFavoritesLocation, "*" + FavoriteExtension)
                     .Order(StringComparer.Ordinal))
        {
            if (Settings.Read(file)[FavoriteSection] is not { } link ||
                !Uri.TryCreate(link["URL"], UriKind.Absolute, out Uri? url) || !url.IsFile)
                continue;

            CatalogPath path = CatalogPath.FromLocal(url.LocalPath, defaultCatalog.PathStyle);
            yield return new FavoriteEntry
            {
                Path = path,
                Name = link["Name"] is { Length: > 0 } name ? name : path.ToString(),
                Size = -1,
                TimeStamp = DateTime.Now,
                IsDirectory = true,
                ParentCatalog = defaultCatalog,
                LinkFile = file
            };
        }
    }

    internal static Entry ToRootEntry(CatalogPath path, string name, ICatalog catalog)
    {
        return new Entry
        {
            Path = path,
            Name = name,
            Size = -1,
            TimeStamp = DateTime.Now,
            IsDirectory = true,
            ParentCatalog = catalog
        };
    }
}