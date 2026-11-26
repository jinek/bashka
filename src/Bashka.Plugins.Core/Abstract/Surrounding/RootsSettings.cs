using Bashka.Plugins.Core.Configuration;

// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace Bashka.Plugins.Core.Abstract.Surrounding;

[SettingsSection("Roots")]
public class RootsSettings
{
    /// <summary>
    ///     Home, user directories (XDG, special folders) and GTK bookmarks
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
