using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """mv "{0}" "{1}" """)]
[ShellScript(typeof(PowerShellExecutor), "Move-Item -LiteralPath '{0}' -Destination '{1}'")]
public record MoveFileMultiScript(CatalogPath SourcePath, CatalogPath DestinationPath)
    : AttributedShellMultiScript(SourcePath, DestinationPath);