using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.Dialog.Abstract;
using Bashka.Plugins.Core.Dialog.Basic;
using Bashka.Plugins.Core.Scoping;
using Bashka.Plugins.Core.Worker.Schedulers;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;
using JetBrains.Annotations;

namespace Bashka.Plugins.Foundation.FileSystem;

/// <summary>
///     Asks where to, like far2l: a new name or a path relative to the current directory.
///     A path ending with "/" is a directory to put the entries into, it is created when missing
/// </summary>
public abstract class CopyOrMoveCommandBase : CatalogCommand<FileSystemCatalog, FileEntry>
{
    protected CopyOrMoveCommandBase() : base(null, true, true)
    {
    }

    [AutoWire] public IDialogProvider DialogProvider { get; [UsedImplicitly] internal set; } = null!;

    [AutoWire] public WorkerTaskFactory WorkerTaskFactory { get; [UsedImplicitly] internal set; } = null!;

    /// <summary>
    ///     When true the directory of the other panel is suggested as the destination
    /// </summary>
    protected virtual bool ToAnotherPanel => true;

    /// <summary>
    ///     When true the source entry disappears from its catalog, so it is marked as moved
    /// </summary>
    protected virtual bool SourceIsGone => false;

    protected abstract string Verb { get; }

    protected override bool SupportsMultipleEntries => true;

    /// <summary>
    ///     The script prints nothing when it succeeds, otherwise it prints the error
    /// </summary>
    protected abstract ShellMultiScript CreateScript(CatalogPath sourcePath, CatalogPath destinationPath);

    /// <summary>
    ///     Catalog of the other panel when it is on the same connection, so one shell reaches both
    /// </summary>
    protected static FileSystemCatalog? GetAnotherFileSystemCatalogIfSameConnection(CommandExecutionContext context)
    {
        return context is
               {
                   Catalog: FileSystemCatalog catalog,
                   AnotherCatalog: FileSystemCatalog anotherCatalog
               }
               && catalog.ShellSession.ShellConnection.IsEquivalentTo(anotherCatalog.ShellSession.ShellConnection)
            ? anotherCatalog
            : null;
    }

    public override async Task ExecuteAsync(CatalogCommandContext<FileSystemCatalog, FileEntry> context)
    {
        CommandExecutionContext innerContext = context.CommandExecutionContext;
        var contextCatalog = (FileSystemCatalog)innerContext.Catalog!;
        FileSystemCatalog? anotherCatalog = GetAnotherFileSystemCatalogIfSameConnection(innerContext);
        IReadOnlyList<FileEntry> entries = context.Entries;
        string what = entries.Count == 1 ? entries[0].Name : $"{entries.Count} items";

        CatalogPath suggestedDirectory = ToAnotherPanel && anotherCatalog?.CurrentPath is { IsRooted: true } path
            ? path
            : contextCatalog.CurrentPath!;
        string suggestion = entries.Count == 1 && suggestedDirectory == contextCatalog.CurrentPath
            ? entries[0].Name
            : suggestedDirectory.Segments.IsEmpty
                ? suggestedDirectory.ToString()
                : $"{suggestedDirectory}/";
        string input = await DialogProvider.ShowOkCancelDialogAsync(
            new StringInputDialog($"{Verb} {what} to", suggestion, InputValidationMode.NotEmpty));

        CatalogPath destination = contextCatalog.CurrentPath! / input;
        bool intoDirectory = entries.Count > 1 || input.EndsWith('/');

        var done = new List<FileEntry>();
        try
        {
            await WorkerTaskFactory.StartNewWorkerTask((_, _, _) =>
                {
                    if (intoDirectory)
                        contextCatalog.ShellSession.ExecuteNonQuery(new MkdirMultiScript(destination));

                    foreach (FileEntry entry in entries)
                    {
                        string[] errors =
                        [
                            .. contextCatalog.ShellSession.PrepareQuery(CreateScript(entry.FullPath, destination))
                                .Cast<string>()
                        ];
                        if (errors.Length > 0)
                            throw new UserErrorException(string.Join(Environment.NewLine, errors));
                        done.Add(entry);
                    }

                    return Task.CompletedTask;
                }, $"{Verb} {what}");
        }
        finally
        {
            foreach (FileEntry entry in done)
            {
                entry.IsMarked = false;
                if (SourceIsGone)
                    entry.MarkMoved();
            }
        }

        CatalogPath newPath = intoDirectory ? destination / entries[0].Name : destination;
        if (newPath.StartsWith(contextCatalog.CurrentPath!))
            await ReloadPanelAsync(innerContext.Panel!, contextCatalog, newPath);
        if (anotherCatalog != null)
            await ReloadPanelAsync(innerContext.AnotherPanel!, anotherCatalog, newPath);
    }

    /// <summary>
    ///     Keeps the marks of the panel and puts its cursor on <paramref name="newPath" /> when it is there
    /// </summary>
    private static async Task ReloadPanelAsync(IPanel panel, ICatalog catalog, CatalogPath newPath)
    {
        string[] marked = [.. panel.MarkedEntries.Select(entry => entry.Name)];
        await catalog.ReloadAsync();

        foreach (Entry entry in catalog.Children.Where(entry => marked.Contains(entry.Name)))
            entry.IsMarked = true;

        if (newPath.Parent == catalog.CurrentPath &&
            catalog.Children.FirstOrDefault(entry => entry.Name == newPath.Name) is { } newEntry)
            panel.SelectedEntry = newEntry;
    }
}