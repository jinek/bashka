using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract.Data;

namespace Bashka.Plugins.Core.Abstract.Surrounding;

public class GoBackCommand : CatalogCommand<ICatalog, GoBackEntry>
{
    public GoBackCommand() : base(string.Empty, true, true)
    {
    }

    public override async Task ExecuteAsync(CatalogCommandContext<ICatalog, GoBackEntry> context)
    {
        IPanel panel = context.CommandExecutionContext.Panel!;
        ICatalog catalog = context.CommandExecutionContext.Catalog!;
        panel.SelectedIndex = -1;

        if (catalog.CanNavigateBack)
        {
            CatalogPath previousPath = catalog.CurrentPath!;

            await catalog.NavigateBack();

            Entry[] currentChildren = [.. panel.CurrentChildren!];
            Entry lastEntry = currentChildren.Single(entry => catalog.CurrentPath!.Combine(entry.Path) == previousPath);
            int index = currentChildren.IndexOf(lastEntry);
            panel.SelectedIndex = index;
        }
        else
        {
            panel.Pop(); //todo: remember position
        }
    }
}