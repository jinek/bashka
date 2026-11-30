using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

namespace Bashka.Helpers;

/// <summary>
///     Path of a catalog: an optional root and names under it, compared the way its <see cref="PathStyle" /> says.
///     Paths of different styles are never equal
/// </summary>
/// <example>
///     <code>
///     CatalogPath.Parse("/home//me/", PathStyle.Posix)          // "/home/me", root "/", segments [home, me]
///     CatalogPath.Parse(@"C:\Users\Me", PathStyle.Windows)      // equals Parse("c:/users/me", PathStyle.Windows)
///     CatalogPath.Parse("./sub/file", PathStyle.Posix)          // "sub/file", relative
///     (CatalogPath)"/home" / "me"                               // "/home/me"
///     (CatalogPath)"docs"                                       // "docs", relative, e.g. a name of a child entry
///     CatalogPath.Empty                                         // "", nor root, nor segments
///     </code>
/// </example>
public sealed class CatalogPath : IEquatable<CatalogPath>
{
    public static readonly CatalogPath Empty = new(string.Empty, [], PathStyle.Posix);

    private CatalogPath(string root, ImmutableArray<string> segments, PathStyle style)
    {
        Root = root;
        Segments = segments;
        Style = style;
    }

    /// <summary>
    ///     "/", "C:\", "\\server\share\" or empty for a relative path
    /// </summary>
    public string Root { get; }

    public ImmutableArray<string> Segments { get; }
    public PathStyle Style { get; }

    public bool IsRooted => Root.Length > 0;
    public bool IsEmpty => !IsRooted && Segments.IsEmpty;

    /// <summary>
    ///     Last segment, or the root when there are no segments
    /// </summary>
    public string Name => Segments.IsEmpty ? Root : Segments[^1];

    /// <summary>
    ///     Null for a root alone and for <see cref="Empty" />, the parent of a single relative segment is empty
    /// </summary>
    public CatalogPath? Parent => Segments.IsEmpty ? null : new CatalogPath(Root, Segments[..^1], Style);

    public bool Equals(CatalogPath? other)
    {
        return other is not null && Segments.Length == other.Segments.Length && StartsWith(other);
    }

    /// <summary>
    ///     Empty segments and "." are dropped, ".." is kept as is: on a remote system it can't be resolved without
    ///     following symlinks
    /// </summary>
    public static CatalogPath Parse(string path, PathStyle style)
    {
        (string root, int rootLength) = style.ParseRoot(path);
        return new CatalogPath(root,
            [
                .. path[rootLength..]
                    .Split([.. style.Separators], StringSplitOptions.RemoveEmptyEntries)
                    .Where(segment => segment != ".")
            ],
            style);
    }

    /// <summary>
    ///     Path of the system Bashka runs on, a relative one is resolved against the current directory
    /// </summary>
    public static CatalogPath FromLocal(string localPath, PathStyle style)
    {
        return Parse(Path.GetFullPath(localPath), style);
    }

    /// <summary>
    ///     <paramref name="path" /> itself when it's rooted, otherwise its segments are appended
    /// </summary>
    public CatalogPath Combine(CatalogPath path)
    {
        if (path.IsRooted || IsEmpty) return path;
        return path.Segments.IsEmpty ? this : new CatalogPath(Root, Segments.AddRange(path.Segments), Style);
    }

    /// <summary>
    ///     True when <paramref name="ancestor" /> is this path or one of its parents
    /// </summary>
    public bool StartsWith(CatalogPath ancestor)
    {
        return Style == ancestor.Style &&
               Style.Comparer.Equals(Root, ancestor.Root) &&
               Segments.Length >= ancestor.Segments.Length &&
               Segments.Take(ancestor.Segments.Length).SequenceEqual(ancestor.Segments, Style.Comparer);
    }

    /// <summary>
    ///     <see cref="Combine" /> with <paramref name="path" /> parsed in the style of <paramref name="basePath" />
    /// </summary>
    /// <example>
    ///     <code>
    ///     (CatalogPath)"/home" / "me/docs"  // "/home/me/docs"
    ///     (CatalogPath)"/home" / "/etc"     // "/etc"
    ///     </code>
    /// </example>
    [SuppressMessage("Usage", "CA2225", Justification = "It is not a division, Combine is the named alternative")]
    public static CatalogPath operator /(CatalogPath basePath, string path)
    {
        return basePath.Combine(Parse(path, basePath.Style));
    }

    public static bool operator ==(CatalogPath? left, CatalogPath? right)
    {
        return left?.Equals(right) ?? right is null;
    }

    public static bool operator !=(CatalogPath? left, CatalogPath? right)
    {
        return !(left == right);
    }

    public static explicit operator string(CatalogPath path)
    {
        return path.ToString();
    }

    /// <summary>
    ///     Parses as <see cref="PathStyle.Posix" />, the style of shell catalogs
    /// </summary>
    [SuppressMessage("Usage", "CA2225", Justification = "Parse is the named alternative")]
    public static explicit operator CatalogPath(string path)
    {
        return Parse(path, PathStyle.Posix);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as CatalogPath);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Style);
        hash.Add(Root, Style.Comparer);
        foreach (string segment in Segments)
            hash.Add(segment, Style.Comparer);
        return hash.ToHashCode();
    }

    public override string ToString()
    {
        return Root + string.Join(Style.Separator, Segments);
    }
}
