namespace Bashka.Helpers;

public static class BashkaHelpers
{
    public const string TemporaryDirectoryPrefix = "Bashka.";

    /// <summary>
    ///     Directory of user data: settings, state, favorites, connections.
    ///     Builds made outside CI keep it next to the binaries
    /// </summary>
    /// <example>
    ///     <code>
    ///     ~/.config/Bashka           // Linux
    ///     %APPDATA%\Bashka           // Windows
    ///     &lt;binaries&gt;/BashkaData     // local build (LOCAL_DATA)
    ///     </code>
    /// </example>
    public static readonly string DataDirectory =
#if LOCAL_DATA
        Path.Combine(AppContext.BaseDirectory, "BashkaData");
#else
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Bashka");
#endif

    /// <summary>
    ///     Started from a desktop launcher or a shortcut rather than from a terminal:
    ///     the current directory is the home or the directory of the binaries
    /// </summary>
    /// <example>
    ///     <code>
    ///     cd ~ &amp;&amp; bashka                // true, same as started from a desktop launcher
    ///     cd &lt;binaries&gt; &amp;&amp; ./bashka   // true
    ///     cd ~/projects &amp;&amp; bashka       // false, started from a terminal
    ///     </code>
    /// </example>
    public static bool IsStartedByLauncher =>
        new[] { Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), AppContext.BaseDirectory }
            .Select(directory => CatalogPath.FromLocal(directory, PathStyle.Local))
            .Contains(CatalogPath.FromLocal(Environment.CurrentDirectory, PathStyle.Local));
}