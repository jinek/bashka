using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.FunctionKeys;
using Bashka.Plugins.Core.Scoping;
using Bashka.Plugins.Core.Worker.Schedulers;
using Bashka.Plugins.Foundation.FileSystem;
using Bashka.Plugins.Foundation.ShellInteraction;
using JetBrains.Annotations;

namespace Bashka.Plugins.Foundation;

public class EditFileCommand(TextEditorSettings settings)
    : CatalogCommand<IPtyExecutor, FileEntry>(TextFileSupport.SupportedExtensions, false, true),
        IFunctionBarCatalogCommand
{
    [AutoWire] public WorkerTaskFactory WorkerTaskFactory { get; [UsedImplicitly] internal set; } = null!;

    public override async Task ExecuteAsync(CatalogCommandContext<IPtyExecutor, FileEntry> context)
    {
        var ptyExecutorCatalog = (IPtyExecutor)context.CommandExecutionContext.Catalog!;
        // todo: but serach for editor must happen thru shell too
        string editor = EditorLocator.FindEditor(settings.Editor)
                        ?? throw new UserErrorException(
                            settings.Editor.Equals(TextEditorSettings.AutoEditor, StringComparison.OrdinalIgnoreCase)
                                ? "No text editor was found. Install edit.net, micro, msedit, or nano and add it to PATH."
                                : $"Text editor '{settings.Editor}' was not found. Change Editor in [TextEditor] " +
                                  "section of a user settings file or set it to auto.");

        if (ptyExecutorCatalog is ShellCatalog { ShellSession.ShellConnection: not LocalSystemShellConnection } and
            IReadStreamCatalog and IWriteStreamCatalog)
        {
            await EditCopyAsync(ptyExecutorCatalog, context.SingleEntry, editor);
            return;
        }

        await ptyExecutorCatalog.ExecuteAsResidentAsync(
            (await ptyExecutorCatalog.ResolveCurrentPathAsync()).ToString(),
            editor, context.SingleEntry.FullPath.ToString(), CancellationToken.None);
    }

    /// <summary>
    ///     The editor runs on this machine, so a remote file is edited in a local copy which is uploaded when saved
    /// </summary>
    private async Task EditCopyAsync(IPtyExecutor catalog, FileEntry entry, string editor)
    {
        DirectoryInfo directory = System.IO.Directory.CreateTempSubdirectory(BashkaHelpers.TemporaryDirectoryPrefix);
        string copyPath = Path.Combine(directory.FullName, entry.FullPath.Name);
        bool keepCopy = false;
        try
        {
            await WorkerTaskFactory.StartNewWorkerTask(
                async (cancellationToken, _, _) =>
                {
                    await System.IO.File.WriteAllBytesAsync(copyPath, Read(entry.FullPath), cancellationToken);
                }, $"Downloading {entry.Name}");
            DateTime downloadedAt = System.IO.File.GetLastWriteTimeUtc(copyPath);

            await catalog.ExecuteAsResidentAsync(directory.FullName, editor, copyPath, CancellationToken.None);

            // a save without changes is uploaded too, e.g. to overwrite changes made on the server meanwhile
            if (System.IO.File.GetLastWriteTimeUtc(copyPath) == downloadedAt)
                return;

            byte[] edited = await System.IO.File.ReadAllBytesAsync(copyPath);
            keepCopy = true;
            await WorkerTaskFactory.StartNewWorkerTask((_, _, _) =>
                {
                    ((IWriteStreamCatalog)catalog).WriteStream(entry.FullPath, new MemoryStream(edited, false));
                    return Task.CompletedTask;
                }, $"Uploading {entry.Name}");
            keepCopy = false;
        }
        catch (UserErrorException exception) when (keepCopy)
        {
            throw new UserErrorException(
                $"{exception.Message}{Environment.NewLine}The edited copy is kept: {copyPath}");
        }
        finally
        {
            if (!keepCopy)
                directory.Delete(true);
        }

        byte[] Read(CatalogPath fullPath)
        {
            using Stream stream = ((IReadStreamCatalog)catalog).ReadStream(fullPath);
            using var content = new MemoryStream();
            stream.CopyTo(content);
            return content.ToArray();
        }
    }
}