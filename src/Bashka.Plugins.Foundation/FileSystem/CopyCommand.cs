using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

namespace Bashka.Plugins.Foundation.FileSystem;

public class CopyCommand : CopyOrMoveCommandBase
{
    protected override string Verb => "Copy";

    /// <summary>
    ///     To another connection <see cref="CopyStreamCommand" /> copies
    /// </summary>
    public override bool CanExecute(CommandExecutionContext context)
    {
        return base.CanExecute(context) && GetAnotherFileSystemCatalogIfSameConnection(context) != null;
    }

    protected override ShellMultiScript CreateScript(CatalogPath sourcePath, CatalogPath destinationPath)
    {
        return new CopyFileMultiScript(sourcePath, destinationPath);
    }
}
