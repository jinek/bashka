using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor),
    "ls -lA --color=never --full-time --group-directories-first --indicator-style=none --show-control-chars --quote-name '{0}'",
    @"^total\s+(?<Size>\d+)$|(?<Type>[bcdlpsD-])(?<Permission>[rwxsStT-]{9})[.+@]?\s+\d+\s+(?<Owner>\S+)\s+(?<Group>\S+)\s+(?<Size>\d+)\s+(?<TimeStamp>\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}:\d{2}(?:\.\d+)?\s*[+-]\d{4})\s+""(?<Name>.+)""$")]
[ShellScript(typeof(PowerShellExecutor),
    """$items = Get-ChildItem -Force -LiteralPath '{1}'; "total`t" + [long](($items | Where-Object {{ -not $_.PSIsContainer }} | Measure-Object Length -Sum).Sum / 1024); $items | Sort-Object {{ -not $_.PSIsContainer }}, Name | ForEach-Object {{ @($(if ($_.PSIsContainer) {{ 'd' }} elseif ($_.LinkType -eq 'SymbolicLink') {{ 'l' }} else {{ '-' }}), $_.Mode.Substring(1), '', '', $(if ($_.PSIsContainer) {{ 0 }} else {{ $_.Length }}), $_.LastWriteTime.ToString('o'), $_.Name) -join "`t" }}""",
    @"^total\t(?<Size>\d+)$|^(?<Type>[dl-])\t(?<Permission>[^\t]*)\t(?<Owner>[^\t]*)\t(?<Group>[^\t]*)\t(?<Size>\d+)\t(?<TimeStamp>[^\t]+)\t(?<Name>[^\t]+)$")]
public record DirShellMultiScript(CatalogPath FullPath) : AttributedShellMultiScript<RawFile>(
    BashExecutor.EscapeSingleQuoted(FullPath.ToString()),
    PowerShellExecutor.EscapeSingleQuoted(FullPath.ToString()));