using Bashka.Helpers;

namespace Bashka.Plugins.Core.Abstract.Surrounding;

public class InvalidPathException : Exception
{
    public InvalidPathException(CatalogPath? currentPath) :
        base($"Invalid path {currentPath}")
    {
        throw new NotImplementedException();
    }
}