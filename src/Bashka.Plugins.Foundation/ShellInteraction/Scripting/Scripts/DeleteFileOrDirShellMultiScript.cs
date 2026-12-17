using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """rm {0} -- '{1}'""")]
[ShellScript(typeof(PowerShellExecutor), "Remove-Item -LiteralPath '{2}' -Recurse -Force")]
public record DeleteFileOrDirShellMultiScript(bool IsDirectory, CatalogPath FullPath) : AttributedShellMultiScript(
    IsDirectory ? "-r " : "",
    BashExecutor.EscapeSingleQuoted(FullPath.ToString()),
    PowerShellExecutor.EscapeSingleQuoted(FullPath.ToString()));