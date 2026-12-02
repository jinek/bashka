using System.Windows.Input;
using Avalonia.Media.Imaging;
using Bashka.Plugins.Core.Dialog.Abstract;
using Bashka.Plugins.Foundation.FileSystem;
using ReactiveUI;

namespace Bashka.Plugins.Foundation;

public sealed class ImageViewerDialogContent : DialogContent, IDisposable
{
    private readonly FileEntry[] _images;
    private readonly Func<FileEntry, Task<Bitmap>> _load;

    public ImageViewerDialogContent(FileEntry[] images, FileEntry entry, Func<FileEntry, Task<Bitmap>> load)
        : base(entry.Name, "small_margin")
    {
        _images = images;
        _load = load;
        Entry = entry;
        PreviousCommand = ReactiveCommand.CreateFromTask(() => ShiftAsync(-1));
        NextCommand = ReactiveCommand.CreateFromTask(() => ShiftAsync(1));
    }

    public FileEntry Entry { get; private set; }
    public Bitmap? Bitmap { get; private set; }
    public ICommand PreviousCommand { get; }
    public ICommand NextCommand { get; }

    public void Dispose()
    {
        Bitmap?.Dispose();
    }

    public async Task ShiftAsync(int offset)
    {
        int index = Array.IndexOf(_images, Entry) + offset;
        if (index < 0 || index >= _images.Length) return;

        FileEntry entry = _images[index];
        Bitmap bitmap = await _load(entry);
        Bitmap? previous = Bitmap;
        Entry = entry;
        Title = entry.Name;
        Bitmap = bitmap;
        previous?.Dispose();
    }
}
