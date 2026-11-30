namespace Bashka.Helpers;

/// <summary>
///     How paths of a file system are written and compared
/// </summary>
/// <example>
///     <code>
///     Posix:   "/home/me/docs"         // root "/", '/' separates, "Docs" and "docs" differ
///     Windows: @"C:\Users\Me\Docs"     // root "C:\", '\' or '/' separate, written with '\', case is ignored
///     Windows: @"\\server\share\docs"  // root @"\\server\share\"
///     </code>
/// </example>
public sealed class PathStyle
{
    public static readonly PathStyle Posix = new('/', ['/'], StringComparer.Ordinal);

    /// <summary>
    ///     Accepts both separators, writes backslashes, ignores case
    /// </summary>
    public static readonly PathStyle Windows = new('\\', ['\\', '/'], StringComparer.OrdinalIgnoreCase);

    private PathStyle(char separator, char[] separators, StringComparer comparer)
    {
        Separator = separator;
        Separators = separators;
        Comparer = comparer;
    }

    /// <summary>
    ///     Style of the system Bashka runs on
    /// </summary>
    public static PathStyle Local => OperatingSystem.IsWindows() ? Windows : Posix;

    public char Separator { get; }
    public IReadOnlyList<char> Separators { get; }
    public StringComparer Comparer { get; }

    /// <summary>
    ///     Root of <paramref name="path" /> written the canonical way and the length it takes in <paramref name="path" />
    /// </summary>
    /// <example>
    ///     <code>
    ///     Posix:   "/home/me"          // ("/", 1)
    ///     Windows: "c:/Users"          // ("c:\", 3)
    ///     Windows: @"\\server\share\x" // (@"\\server\share\", 15)
    ///     any:     "docs/readme"       // ("", 0)
    ///     </code>
    /// </example>
    internal (string Root, int Length) ParseRoot(string path)
    {
        if (this == Posix)
            return path.StartsWith(Separator) ? (Separator.ToString(), 1) : (string.Empty, 0);

        if (path.Length >= 2 && char.IsAsciiLetter(path[0]) && path[1] == ':')
            return ($"{path[..2]}{Separator}", path.Length > 2 && IsSeparator(path[2]) ? 3 : 2);

        if (path.Length >= 2 && IsSeparator(path[0]) && IsSeparator(path[1]))
        {
            string[] parts = path[2..].Split([.. Separators], 3);
            if (parts is [{ Length: > 0 } server, { Length: > 0 } share, ..])
                return ($"{Separator}{Separator}{server}{Separator}{share}{Separator}",
                    2 + server.Length + 1 + share.Length + (parts.Length > 2 ? 1 : 0));
        }

        return path.Length > 0 && IsSeparator(path[0]) ? (Separator.ToString(), 1) : (string.Empty, 0);
    }

    private bool IsSeparator(char character)
    {
        return Separators.Contains(character);
    }

    public override string ToString()
    {
        return this == Posix ? nameof(Posix) : nameof(Windows);
    }
}
