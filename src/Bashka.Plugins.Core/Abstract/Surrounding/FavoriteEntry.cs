using Bashka.Plugins.Core.Abstract.Data;

namespace Bashka.Plugins.Core.Abstract.Surrounding;

/// <summary>
///     Directory added to favorites by the user, deleting <see cref="LinkFile" /> removes it from favorites
/// </summary>
public sealed class FavoriteEntry : Entry
{
    public required string LinkFile { get; init; }
}
