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

        panel?.SelectedEntry = content.Entry;
    }

    private async Task<Bitmap> LoadAsync(FileEntry entry)
    {
        Bitmap bitmap = null!;
        await workerTaskFactory.StartNewWorkerTask((_, _, _) =>
        {
            using Stream stream = ((IReadStreamCatalog)entry.ParentCatalog).ReadStream(entry.FullPath);
            // Skia takes the whole image into memory by a single read, while network streams return it in portions
            using var image = new MemoryStream((int)entry.Size);
            stream.CopyTo(image);
            image.Position = 0;
            bitmap = new Bitmap(image);
            return Task.CompletedTask;
        });
        return bitmap;
    }
}
