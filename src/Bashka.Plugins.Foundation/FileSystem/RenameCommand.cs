using Bashka.Plugins.Core.Abstract.Data;

namespace Bashka.Plugins.Foundation.FileSystem;

/// <summary>
///     Shift+F6 of far2l: the entry under the cursor, even when other entries are marked
/// </summary>
public class RenameCommand : MoveCommand
{
    protected override bool ToAnotherPanel => false;

    public override bool CanExecute(CommandExecutionContext context)
    {
        return base.CanExecute(AtCursor(context));
    }

    public override Task ExecuteAsync(CatalogCommandContext<FileSystemCatalog, FileEntry> context)
    {
        return base.ExecuteAsync(new CatalogCommandContext<FileSystemCatalog, FileEntry>(
            AtCursor(context.CommandExecutionContext)));
    }

    private static CommandExecutionContext AtCursor(CommandExecutionContext context)
    {
        return context with { Entries = context.Panel?.SelectedEntry is { } entry ? [entry] : [] };
    }
}
