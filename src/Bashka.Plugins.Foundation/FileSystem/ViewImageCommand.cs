using Avalonia.Media.Imaging;
using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.Dialog.Abstract;
using Bashka.Plugins.Core.FunctionKeys;
using Bashka.Plugins.Core.Worker.Schedulers;

namespace Bashka.Plugins.Foundation.FileSystem;

public class ViewImageCommand(IDialogProvider dialogProvider, WorkerTaskFactory workerTaskFactory)
    : CatalogCommand<IReadStreamCatalog, FileEntry>(ImageFileSupport.SupportedExtensions, false, true),
        IFunctionBarCatalogCommand
{
    public const long MaxFileSize = 16 * 1024 * 1024;

    protected override bool CanExecuteForEntry(Entry entry)
    {
        return base.CanExecuteForEntry(entry) && entry.Size <= MaxFileSize;
    }

    public override async Task ExecuteAsync(CatalogCommandContext<IReadStreamCatalog, FileEntry> context)
    {
        FileEntry entry = context.SingleEntry;
        IPanel? panel = context.CommandExecutionContext.Panel;
        FileEntry[] images = [.. panel?.CurrentChildren?.OfType<FileEntry>().Where(CanExecuteForEntry) ?? []];
        if (!images.Contains(entry))
            images = [entry];

        using var content = new ImageViewerDialogContent(images, entry, LoadAsync);
        await content.ShiftAsync(0);
        await dialogProvider.ShowDialogAsync(content);

        if (panel != null)
            panel.SelectedEntry = content.Entry;
    }

    private async Task<Bitmap> LoadAsync(FileEntry entry)
    {
        Bitmap bitmap = null!;
        await workerTaskFactory.StartNewWorkerTask((_, _, _) =>
        {
            using Stream stream = ((IReadStreamCatalog)entry.ParentCatalog).ReadStream(entry.FullPath);
            bitmap = new Bitmap(stream);
            return Task.CompletedTask;
        });
        return bitmap;
    }
}
