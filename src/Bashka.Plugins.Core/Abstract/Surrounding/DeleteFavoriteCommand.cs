using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Dialog.Abstract;
using Bashka.Plugins.Core.Dialog.Basic;
using Bashka.Plugins.Core.Worker.Schedulers;

namespace Bashka.Plugins.Core.Abstract.Surrounding;

public sealed class DeleteFavoriteCommand(IDialogProvider dialogProvider, WorkerTaskFactory workerTaskFactory)
    : CatalogCommand<ICatalog, FavoriteEntry>(null, true, false)
{
    protected override bool SupportsMultipleEntries => true;

    public override async Task ExecuteAsync(CatalogCommandContext<ICatalog, FavoriteEntry> context)
    {
        IReadOnlyList<FavoriteEntry> entries = context.Entries;
        string what = entries.Count == 1 ? entries[0].Name : $"{entries.Count} favorites";
        bool confirmed = await dialogProvider.ShowDialogAsync(new OkCancelQuestionDialogContent("Confirm delete",
            $"Remove {what} from favorites?"));
        if (!confirmed) return;

        await workerTaskFactory.StartNewWorkerTask((_, _, _) =>
            {
                foreach (FavoriteEntry entry in entries)
                    System.IO.File.Delete(entry.LinkFile);
                return Task.CompletedTask;
            }, $"Removing {what} from favorites");

        CommandExecutionContext executionContext = context.CommandExecutionContext;
        await Task.WhenAll(executionContext.Catalog!.NavigateAsync(string.Empty),
            executionContext.Panel!.RootsCatalog.NavigateAsync(string.Empty),
            executionContext.AnotherPanel!.RootsCatalog.NavigateAsync(string.Empty));
    }
}