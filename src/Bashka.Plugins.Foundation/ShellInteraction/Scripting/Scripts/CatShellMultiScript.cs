using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "cat '{0}' && echo", @"^(?<Line>.*)$")]
[ShellScript(typeof(PowerShellExecutor), "Get-Content -LiteralPath '{1}' -Encoding UTF8", @"^(?<Line>.*)$")]
public record CatShellMultiScript(CatalogPath FullPath) : AttributedShellMultiScript<CatLine>(
    BashExecutor.EscapeSingleQuoted(FullPath.ToString()),
    PowerShellExecutor.EscapeSingleQuoted(FullPath.ToString()));