using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Foundation.FileSystem;

namespace Bashka.Plugins.Archives;

public abstract class ArchiveCatalogBase : PathCatalog, IArchiveCatalog, IDisposable
{
    private readonly Lazy<IReadOnlyList<FileEntry>> _allEntries;
    private readonly Stream _stream;

    protected ArchiveCatalogBase(Stream stream, Entry entry)
    {
        _stream = stream;
        ArchiveEntry = entry;
        _allEntries = new Lazy<IReadOnlyList<FileEntry>>(ReadAllEntries);
        NotifyDependentProperties(nameof(CurrentPath), nameof(Title));
    }

    protected Entry ArchiveEntry { get; }
    protected Stream? ArchiveStream { get; private set; }

    protected IReadOnlyList<FileEntry> Entries => _allEntries.Value;

    private string ShortArchiveName
    {
        get
        {
            const int maxArchiveNameLength = 20;
            string name = ArchiveEntry.Name;
            return name.Length <= maxArchiveNameLength ? name : $"...{name[^(maxArchiveNameLength - 3)..]}";
        }
    }

    public abstract Stream ReadStream(CatalogPath fullPath);

    public override string Title => CurrentPath is { IsEmpty: false }
        ? $"{ShortArchiveName}/{CurrentPath}"
        : ArchiveEntry.Name;

    /// <summary>
    ///     The root of the archive is an empty path, so the amount of path segments can not be used here
    /// </summary>
    public override bool CanNavigateBack => CurrentPath is { IsEmpty: false };

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual Stream PrepareStream(Stream stream)
    {
        return stream;
    }

    protected abstract IReadOnlyList<FileEntry> ReadAllEntries();

    /// <summary>
    ///     Paths inside of archives are relative and may be backslash separated or start with "./" like in tar
    /// </summary>
    protected static CatalogPath EntryPath(string archivedName)
    {
        return CatalogPath.Parse(archivedName.Replace('\\', '/').TrimStart('/'), PathStyle.Posix);
    }

    protected FileEntry CreateEntry(CatalogPath fullPath, long size, DateTime timeStamp, bool isDirectory)
    {
        string name = fullPath.Name;

        return new FileEntry
        {
            Path = (CatalogPath)name,
            Name = name,
            FullPath = fullPath,
            Size = size,
            TimeStamp = timeStamp,
            Category = name.StartsWith('.') ? EntryCategory.Hidden : EntryCategory.Default,
            IsDirectory = isDirectory,
            ParentCatalog = this
        };
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing) ArchiveStream?.Dispose();
    }

    protected override Task<IEnumerable<Entry>> GetChildrenInternal()
    {
        ArchiveStream ??= PrepareStream(_stream);
        return Task.FromResult<IEnumerable<Entry>>(ListDirectory(Entries, CurrentPath!,
            (path, timeStamp) => CreateEntry(path, 0, timeStamp, true)));
    }

    /// <summary>
    ///     Children of <paramref name="directory" /> among all entries of an archive, directories go first.
    ///     A directory without an own entry is created by <paramref name="createDirectoryEntry" /> from the entries inside
    ///     of it
    /// </summary>
    public static IReadOnlyList<FileEntry> ListDirectory(IEnumerable<FileEntry> allEntries, CatalogPath directory,
        Func<CatalogPath, DateTime, FileEntry> createDirectoryEntry)
    {
        int depth = directory.Segments.Length;
        var directories = new Dictionary<string, FileEntry>();
        var files = new List<FileEntry>();

        foreach (FileEntry entry in allEntries)
        {
            //the directory itself is skipped too
            if (!entry.FullPath.StartsWith(directory) || entry.FullPath.Segments.Length == depth)
                continue;

            string name = entry.FullPath.Segments[depth];
            if (entry.FullPath.Segments.Length > depth + 1)
            {
                if (!directories.ContainsKey(name))
                    directories.Add(name, createDirectoryEntry(directory / name, entry.TimeStamp));
            }
            else if (entry.IsDirectory)
            {
                directories.TryAdd(name, entry);
            }
            else
            {
                files.Add(entry);
            }
        }

        return [.. directories.Values, .. files];
    }
}