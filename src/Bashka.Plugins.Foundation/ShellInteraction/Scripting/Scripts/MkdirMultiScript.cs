using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "mkdir -p '{0}'")]
[ShellScript(typeof(PowerShellExecutor), "[IO.Directory]::CreateDirectory('{1}') | Out-Null")]
public record MkdirMultiScript(CatalogPath FullPath) : AttributedShellMultiScript(
    BashExecutor.EscapeSingleQuoted(FullPath.ToString()),
    PowerShellExecutor.EscapeSingleQuoted(FullPath.ToString()));