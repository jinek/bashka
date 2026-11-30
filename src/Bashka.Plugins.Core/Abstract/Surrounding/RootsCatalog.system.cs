using System.Runtime.Versioning;
using System.Text.RegularExpressions;
using Bashka.Helpers;

namespace Bashka.Plugins.Core.Abstract.Surrounding;

public partial class RootsCatalog
{
    private IEnumerable<(string Path, string? Label)> GetDeclaredImportantSystemDirectories()
    {
        if (settings.ShowStartupDirectory && !BashkaHelpers.IsStartedByLauncher)
            yield return (Environment.CurrentDirectory, null);

        if (settings.ShowPresavedDirectories)
            foreach (string path in new[]
                     {
                         commanderSettings.StartupLocationLeft,
                         commanderSettings.StartupLocationRight,
                         state.LeftPath,
                         state.RightPath
                     }.OfType<string>())
                yield return (path, null);

        if (settings.ShowSystemFavorites)
            foreach ((string Path, string? Label) favorite in GetSystemFavorites())
                yield return favorite;
    }

    private static IEnumerable<(string Path, string? Label)> GetSystemFavorites()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        // XDG_CONFIG_HOME on Linux
        string configDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        yield return (home, "Home");

        foreach (string directory in ReadLines(Path.Combine(configDirectory, "user-dirs.dirs"))
                     .Select(line => XdgUserDirectoryRegex().Match(line))
                     .Where(match => match.Success)
                     .Select(match => match.Groups["path"].Value.Replace("$HOME", home)))
            yield return (directory, Path.GetFileName(Path.TrimEndingDirectorySeparator(directory)));

        foreach (string[] bookmark in ReadLines(Path.Combine(configDirectory, "gtk-3.0", "bookmarks"))
                     .Select(line => line.Split(' ', 2)))
            if (Uri.TryCreate(bookmark[0], UriKind.Absolute, out Uri? url) && url.IsFile)
                yield return (url.LocalPath,
                    bookmark is [_, var label] && label.Trim() is { Length: > 0 } trimmed ? trimmed : null);

        if (OperatingSystem.IsWindows())
            foreach ((string Path, string? Label) folder in QuickAccess())
                yield return folder;
        yield break;

        static IEnumerable<string> ReadLines(string file)
        {
            return File.Exists(file) ? File.ReadLines(file) : [];
        }
    }

    /// <summary>
    ///     Folders pinned to Quick access of Explorer and the frequent ones
    /// </summary>
    [SupportedOSPlatform("windows")]
    private static IEnumerable<(string Path, string? Label)> QuickAccess()
    {
        if (Type.GetTypeFromProgID("Shell.Application") is not { } shellType) yield break;

        dynamic shell = Activator.CreateInstance(shellType)!;
        foreach (dynamic item in shell.Namespace("shell:::{679f85cb-0220-4080-b29b-5540cc05aab6}").Items())
            if (item.IsFolder && item.IsFileSystem)
                yield return ((string)item.Path, (string)item.Name);
    }

    [GeneratedRegex("""^\s*XDG_\w+_DIR\s*=\s*"(?<path>[^"]*)"\s*$""")]
    private static partial Regex XdgUserDirectoryRegex();
}