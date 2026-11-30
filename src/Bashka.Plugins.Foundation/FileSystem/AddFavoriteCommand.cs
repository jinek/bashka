using Bashka.Plugins.Core.Abstract;
using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.FunctionKeys;
using Bashka.Plugins.Core.Scoping;
using Bashka.Plugins.Core.Worker.Schedulers;
using Bashka.Plugins.Foundation.ShellInteraction;

namespace Bashka.Plugins.Foundation.FileSystem;

/// <summary>
///     Adds the current directory of the local file system to favorites of <see cref="RootsCatalog" />
/// </summary>
public class AddFavoriteCommand(WorkerTaskFactory workerTaskFactory)
    : TypeKeyedObject, IFunctionBarCommand<FileSystemCatalog>
{
    public bool CanExecute(CommandExecutionContext context)
    {
        return context is
        {
            Catalog: FileSystemCatalog { CurrentPath.IsEmpty: false },
            Panel.ShellConnection: LocalSystemShellConnection
        };
    }

    public async Task ExecuteAsync(CommandExecutionContext context)
    {
        CatalogPath path = context.Catalog!.CurrentPath!;
        if (context.Panel!.Roots.OfType<FavoriteEntry>().Any(favorite => favorite.Path == path))
            throw new UserErrorException($"{path} is already in favorites");

        await workerTaskFactory.StartNewWorkerTask(async (cancellationToken, _, _) =>
            {
                string name = path.Segments.IsEmpty ? "root" : path.Name;
                string file = Path.Combine(RootsCatalog.UserFavoritesLocation, name + RootsCatalog.FavoriteExtension);
                for (int index = 2; File.Exists(file); index++)
                    file = Path.Combine(RootsCatalog.UserFavoritesLocation,
                        $"{name} ({index}){RootsCatalog.FavoriteExtension}");

                Directory.CreateDirectory(RootsCatalog.UserFavoritesLocation);
                await File.WriteAllTextAsync(file, $"""
                                                    [{RootsCatalog.FavoriteSection}]
                                                    Type=Link
                                                    Name={path}
                                                    URL={new Uri(path.ToString()).AbsoluteUri}

                                                    """, cancellationToken);
            }, $"Adding {path} to favorites");

        await Task.WhenAll(context.Panel.RootsCatalog.ReloadAsync(),
            context.AnotherPanel!.RootsCatalog.ReloadAsync());
    }
}