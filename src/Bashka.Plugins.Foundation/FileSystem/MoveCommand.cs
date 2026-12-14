using Bashka.Helpers;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

namespace Bashka.Plugins.Foundation.FileSystem;

public class MoveCommand : CopyOrMoveCommandBase
{
    protected override string Verb => "Rename or move";

    protected override bool SourceIsGone => true;

    protected override ShellMultiScript CreateScript(CatalogPath sourcePath, CatalogPath destinationPath)
    {
        return new MoveFileMultiScript(sourcePath, destinationPath);
    }
}
