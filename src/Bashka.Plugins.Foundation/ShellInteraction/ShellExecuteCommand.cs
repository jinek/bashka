using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Foundation.FileSystem;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

namespace Bashka.Plugins.Foundation.ShellInteraction;

public class ShellExecuteCommand : CatalogCommand<ShellCatalog, FileEntry>
{
    public ShellExecuteCommand() : base(null, false, true)
    {
    }

    public override Task ExecuteAsync(CatalogCommandContext<ShellCatalog, FileEntry> context)
    {
        FileEntry entry = context.SingleEntry;
        var catalog = (ShellCatalog)entry.ParentCatalog;
        // applications of a server have no display, they would wait for input of the shell instead
        if (catalog.ShellSession.ShellConnection is not LocalSystemShellConnection)
            throw new UserErrorException(
                $"Files on {catalog.ShellSession.ShellConnection.Title} can't be opened, use View (F3) or Edit (F4)");

        catalog.ShellSession.ExecuteNonQuery(new ShellExecuteMultiScript(entry.Name));
        return Task.CompletedTask;
    }
}