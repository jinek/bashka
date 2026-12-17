using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "mv '{0}' '{1}'")]
[ShellScript(typeof(PowerShellExecutor), "Move-Item -LiteralPath '{2}' -Destination '{3}' -Force")]
public record MoveFileMultiScript(CatalogPath SourcePath, CatalogPath DestinationPath) : AttributedShellMultiScript(
    BashExecutor.EscapeSingleQuoted(SourcePath.ToString()),
    BashExecutor.EscapeSingleQuoted(DestinationPath.ToString()),
    PowerShellExecutor.EscapeSingleQuoted(SourcePath.ToString()),
    PowerShellExecutor.EscapeSingleQuoted(DestinationPath.ToString()));