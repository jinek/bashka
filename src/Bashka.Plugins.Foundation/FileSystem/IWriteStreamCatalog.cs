using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract;

namespace Bashka.Plugins.Foundation.FileSystem;

public interface IWriteStreamCatalog : ICatalog
{
    void WriteStream(CatalogPath fullPath, Stream stream);
}