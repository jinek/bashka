using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "cp '{0}' '{1}'")]
[ShellScript(typeof(PowerShellExecutor), "Copy-Item -LiteralPath '{2}' -Destination '{3}' -Recurse")]
public record CopyFileMultiScript(CatalogPath SourcePath, CatalogPath DestinationPath) : AttributedShellMultiScript(
    BashExecutor.EscapeSingleQuoted(SourcePath.ToString()),
    BashExecutor.EscapeSingleQuoted(DestinationPath.ToString()),
    PowerShellExecutor.EscapeSingleQuoted(SourcePath.ToString()),
    PowerShellExecutor.EscapeSingleQuoted(DestinationPath.ToString()));