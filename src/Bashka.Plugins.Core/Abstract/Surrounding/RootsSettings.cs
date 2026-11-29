using Bashka.Plugins.Core.Configuration;

// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace Bashka.Plugins.Core.Abstract.Surrounding;

[SettingsSection("Roots")]
public class RootsSettings
{
    /// <summary>
    ///     Home and the directories of the desktop: XDG user directories, GTK bookmarks, Quick access of Windows
    /// </summary>
    public bool ShowSystemFavorites { get; init; }

    /// <summary>
    ///     Directory Bashka was started in from a terminal
    /// </summary>
    public bool ShowStartupDirectory { get; init; }

    /// <summary>
    ///     Startup locations of panels from settings and their last locations from the state
    /// </summary>
    public bool ShowPresavedDirectories { get; init; }
}
