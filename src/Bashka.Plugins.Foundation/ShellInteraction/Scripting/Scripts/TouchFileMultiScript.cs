using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "touch '{0}'")]
[ShellScript(typeof(PowerShellExecutor),
    """if ([IO.File]::Exists('{1}')) {{ [IO.File]::SetLastWriteTime('{1}', [DateTime]::Now) }} else {{ [IO.File]::Open('{1}', 'OpenOrCreate').Dispose() }}""")]
public record TouchFileMultiScript(CatalogPath FullPath) : AttributedShellMultiScript(
    BashExecutor.EscapeSingleQuoted(FullPath.ToString()),
    PowerShellExecutor.EscapeSingleQuoted(FullPath.ToString()));