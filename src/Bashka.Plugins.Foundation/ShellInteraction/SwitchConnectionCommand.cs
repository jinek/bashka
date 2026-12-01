using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.Orthodox;
using Bashka.Plugins.Core.Scoping;
using Bashka.Plugins.Core.Worker.Schedulers;
using JetBrains.Annotations;

namespace Bashka.Plugins.Foundation.ShellInteraction;

public class SwitchConnectionCommand() : CatalogCommand<ICatalog, SwitchConnectionEntry>(null, false, true)
{
    [AutoWire] public WorkerTaskFactory WorkerTaskFactory { get; [UsedImplicitly] internal set; } = null!;

    public override async Task ExecuteAsync(CatalogCommandContext<ICatalog, SwitchConnectionEntry> context)
    {
        IPanel panel = context.CommandExecutionContext.Panel!;
        SwitchConnectionEntry entry = context.SingleEntry;
        IShellConnection shellConnection = null!;
        await WorkerTaskFactory.StartNewWorkerTask((cancellationToken, _, _) =>
        {
            shellConnection = entry.ConnectionFactory(cancellationToken);
            return Task.CompletedTask;
        }, "Connecting...");

        //todo: how to properly dispose the scope without disposing underlying objects?
        OrthodoxCommander orthodoxCommander = context.CommandExecutionContext.OrthodoxCommander!;

        IPanel newPanel = orthodoxCommander.RecreatePanel(panel, shellConnection);
        // every panel connects on its own
        (panel.ShellConnection as IDisposable)?.Dispose();
        newPanel.SelectedIndex = -1;
        await Task.Yield(); //todo: seems some avalonia bug??
        newPanel.IsFocused = true;
        newPanel.SelectedIndex = 0;
    }
}