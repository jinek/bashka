using System.Globalization;
using Bashka.Helpers;
using Bashka.Plugins.Archives.Bsdtar.Scripts;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Foundation.FileSystem;
using Bashka.Plugins.Foundation.ShellInteraction;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

namespace Bashka.Plugins.Archives.Bsdtar;

/// <summary>
///     Formats are whatever "bsdtar" (libarchive) supports: 7z, rar, tar.bz2, tar.xz etc.
/// </summary>
public class BsdtarArchiveCatalog : ShellCatalog, IReadStreamCatalog
{
    private const int MaxArchiveNameLength = 20;


    public BsdtarArchiveCatalog(FileEntry archiveEntry)
    {
        ArchiveEntry = archiveEntry;
        NotifyDependentProperties(nameof(CurrentPath), nameof(Title));
    }

    internal FileEntry ArchiveEntry { get; }

    private string ShortArchiveName
    {
        get
        {
            string name = ArchiveEntry.Name;
            return name.Length <= MaxArchiveNameLength ? name : $"...{name[^(MaxArchiveNameLength - 3)..]}";
        }
    }

    public Stream ReadStream(CatalogPath fullPath)
    {
        var content = new MemoryStream();
        using var writer = new StreamWriter(content, leaveOpen: true);

        foreach (CatLine catLine in ShellSession.PrepareQuery(
                     new BsdtarExtractShellMultiScript(ArchiveEntry.FullPath, fullPath)))
            writer.WriteLine(catLine.Line);

        writer.Flush();
        content.Position = 0;
        return content;
    }

    public override string Title => CurrentPath is { IsEmpty: false }
        ? $"{ShortArchiveName}/{CurrentPath}"
        : ArchiveEntry.Name;

    /// <summary>
    ///     The root of the archive is an empty path, so the amount of path segments can not be used here
    /// </summary>
    public override bool CanNavigateBack => CurrentPath is { IsEmpty: false };

    private FileEntry CreateEntry(RawBsdtarEntry rawEntry)
    {
        CatalogPath entryPath = EntryPath(rawEntry.Name);
        string name = entryPath.Name;

        return new FileEntry
        {
            Path = (CatalogPath)name,
            Name = name,
            FullPath = entryPath,
            Size = long.Parse(rawEntry.Size),
            TimeStamp = ParseTimeStamp(rawEntry.Month, rawEntry.Day, rawEntry.TimeOrYear),
            Category = name.StartsWith('.') ? EntryCategory.Hidden : EntryCategory.Default,
            IsDirectory = rawEntry.Type == "d",
            ParentCatalog = this
        };
    }

    private FileEntry CreateDirectoryEntry(CatalogPath entryPath, DateTime timeStamp)
    {
        string name = entryPath.Name;
        return new FileEntry
        {
            Path = (CatalogPath)name,
            Name = name,
            FullPath = entryPath,
            TimeStamp = timeStamp,
            Category = name.StartsWith('.') ? EntryCategory.Hidden : EntryCategory.Default,
            IsDirectory = true,
            ParentCatalog = this
        };
    }

    /// <summary>
    ///     Paths of the listing are converted to the paths of entries: slash separated, without a leading
    ///     "./" of tar based formats and without a trailing slash of directories. Symlinks are listed as "link -&gt; target".
    /// </summary>
    private static CatalogPath EntryPath(string listedName)
    {
        int symlinkArrowIndex = listedName.IndexOf(" -> ", StringComparison.Ordinal);
        string result = symlinkArrowIndex >= 0 ? listedName[..symlinkArrowIndex] : listedName;
        return CatalogPath.Parse(result.TrimStart('/'), PathStyle.Posix);
    }

    private static DateTime ParseTimeStamp(string month, string day, string timeOrYear)
    {
        string text = timeOrYear.Contains(':')
            ? $"{month} {day} {DateTime.Now.Year} {timeOrYear}"
            : $"{month} {day} {timeOrYear}";

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime result)
            ? result
            : DateTime.Now;
    }

    protected override Task<IEnumerable<Entry>> GetChildrenInternal()
    {
        //todo: low: this duplictaes ArchiveCatalogBase
        CatalogPath currentPath = CurrentPath!;
        int depth = currentPath.Segments.Length;

        var directories = new Dictionary<string, FileEntry>();
        var files = new List<FileEntry>();

        IReadOnlyList<FileEntry> allEntries =
        [
            .. ShellSession.PrepareQuery(new BsdtarListShellMultiScript(ArchiveEntry.FullPath)).Select(CreateEntry)
        ];

        foreach (FileEntry archiveEntry in allEntries)
        {
            //the directory itself is skipped too
            if (!archiveEntry.FullPath.StartsWith(currentPath) || archiveEntry.FullPath.Segments.Length == depth)
                continue;

            string name = archiveEntry.FullPath.Segments[depth];
            if (archiveEntry.FullPath.Segments.Length == depth + 1)
            {
                if (archiveEntry.IsDirectory)
                    directories.TryAdd(name, archiveEntry);
                else
                    files.Add(archiveEntry);
                continue;
            }

            //a directory can be listed by an own entry and by entries inside of it, so it's deduplicated
            if (!directories.ContainsKey(name))
                directories.Add(name, CreateDirectoryEntry(currentPath / name, archiveEntry.TimeStamp));
        }

        return Task.FromResult<IEnumerable<Entry>>([
            .. directories.Values,
            .. files
        ]);
    }
}