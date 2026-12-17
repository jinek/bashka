using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """touch "{0}" """)]
[ShellScript(typeof(PowerShellExecutor),
    """if ([IO.File]::Exists('{0}')) {{ [IO.File]::SetLastWriteTime('{0}', [DateTime]::Now) }} else {{ [IO.File]::Create('{0}').Dispose() }}""")]
public record TouchFileMultiScript(CatalogPath FullPath)
    : AttributedShellMultiScript(FullPath);