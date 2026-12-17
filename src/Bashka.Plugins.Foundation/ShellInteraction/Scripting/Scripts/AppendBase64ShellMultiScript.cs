using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "printf '%s' '{1}' | base64 -d >> '{0}'")]
[ShellScript(typeof(PowerShellExecutor),
    """$bytes = [Convert]::FromBase64String('{1}'); $file = [IO.File]::Open('{2}', 'Append'); try {{ $file.Write($bytes, 0, $bytes.Length) }} finally {{ $file.Dispose() }}""")]
public record AppendBase64ShellMultiScript(CatalogPath FullPath, string Base64Chunk) : AttributedShellMultiScript(
    BashExecutor.EscapeSingleQuoted(FullPath.ToString()),
    Base64Chunk,
    PowerShellExecutor.EscapeSingleQuoted(FullPath.ToString()));