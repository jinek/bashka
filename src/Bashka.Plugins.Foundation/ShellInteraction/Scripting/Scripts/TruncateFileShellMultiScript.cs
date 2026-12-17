using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """: > "{0}" """)]
[ShellScript(typeof(PowerShellExecutor), "[IO.File]::WriteAllBytes('{0}', [byte[]]::new(0))")]
public record TruncateFileShellMultiScript(CatalogPath FullPath)
    : AttributedShellMultiScript(FullPath);