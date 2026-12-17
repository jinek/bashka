using Bashka.Helpers;
using Bashka.Plugins.Foundation.ShellInteraction;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

namespace Bashka.Plugins.Archives.Bsdtar.Scripts;

[ShellScript(typeof(BashExecutor), "bsdtar -xOf '{0}' '{1}' && echo", "^(?<Line>.+)$")]
public record BsdtarExtractShellMultiScript(CatalogPath ArchivePath, CatalogPath EntryPath)
    : AttributedShellMultiScript<CatLine>(
        BashExecutor.EscapeSingleQuoted(ArchivePath.ToString()),
        BashExecutor.EscapeSingleQuoted(EntryPath.ToString()));