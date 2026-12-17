using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """: > "{0}" """)]
// not created anew: Windows refuses that for hidden and system files
[ShellScript(typeof(PowerShellExecutor),
    "$file = [IO.File]::Open('{0}', 'OpenOrCreate', 'Write'); try {{ $file.SetLength(0) }} finally {{ $file.Dispose() }}")]
public record TruncateFileShellMultiScript(CatalogPath FullPath)
    : AttributedShellMultiScript(FullPath);