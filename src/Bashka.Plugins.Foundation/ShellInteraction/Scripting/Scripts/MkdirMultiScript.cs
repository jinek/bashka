using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """mkdir -p "{0}" """)]
[ShellScript(typeof(PowerShellExecutor), "[IO.Directory]::CreateDirectory('{0}') | Out-Null")]
public record MkdirMultiScript(CatalogPath FullPath)
    : AttributedShellMultiScript(FullPath);