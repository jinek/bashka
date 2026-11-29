namespace Bashka.Helpers;

public static class BashkaHelpers
{
    private const char DirectorySeparator = '/';
    private static readonly char[] DirectorySeparators = [DirectorySeparator, Path.DirectorySeparatorChar];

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
            .Select(Normalize)
            .Contains(Normalize(Environment.CurrentDirectory));

    /// <summary>
    ///     Full path of <paramref name="directory" /> without the trailing separator, a root keeps its one
    /// </summary>
    /// <example>
    ///     <code>
    ///     Normalize("/home/me/docs/")  // "/home/me/docs"
    ///     Normalize("/")               // "/"
    ///     Normalize("docs/../src")     // "/tmp/src" when the current directory is /tmp
    ///     </code>
    /// </example>
    public static string Normalize(string directory)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
    }

    /// <summary>
    ///     Joins catalog path segments by '/': empty segments are skipped, a rooted segment starts the path over
    /// </summary>
    /// <example>
    ///     <code>
    ///     PathJoin("/home", "me")                        // "/home/me"
    ///     PathJoin("/home/", "me")                       // "/home/me"
    ///     PathJoin("/home", "", "me")                    // "/home/me"
    ///     PathJoin("/home/me", "/etc")                   // "/etc"
    ///     PathJoin("everything", "user favorites")       // "everything/user favorites"
    ///     PathJoin("", "roots")                          // "roots"
    ///     PathJoin(PathSegments("/home/me/docs")[..^1])  // "/home/me", the parent
    ///     </code>
    /// </example>
    public static string PathJoin(params string[] pathSegments)
    {
        string result = string.Empty;
        foreach (string segment in pathSegments)
        {
            if (segment.Length == 0)
                continue;
            if (result.Length == 0 || Path.IsPathRooted(segment))
                result = segment;
            else if (DirectorySeparators.Contains(result[^1]))
                result += segment;
            else
                result = $"{result}{DirectorySeparator}{segment}";
        }

        return result;
    }

    /// <summary>
    ///     Splits a catalog path by both separators, the root ('/', 'C:\') goes first as a segment of its own
    /// </summary>
    /// <example>
    ///     <code>
    ///     PathSegments("/home/me/docs")              // ["/", "home", "me", "docs"]
    ///     PathSegments("/home//me/")                 // ["/", "home", "me"]
    ///     PathSegments("/")                          // ["/"]
    ///     PathSegments(@"C:\Users\me")               // [@"C:\", "Users", "me"] on Windows
    ///     PathSegments("everything/user favorites")  // ["everything", "user favorites"]
    ///     PathSegments("")                           // []
    ///     </code>
    /// </example>
    public static string[] PathSegments(string path)
    {
        string root = path.StartsWith(DirectorySeparator)
            ? DirectorySeparator.ToString()
            : Path.GetPathRoot(path) ?? string.Empty;
        string[] names = path[root.Length..].Split(DirectorySeparators, StringSplitOptions.RemoveEmptyEntries);
        return root.Length == 0 ? names : [root, ..names];
    }
}