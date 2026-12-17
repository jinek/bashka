namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor),
    @"df --output=target | tail -n +2",
    @"(?<Target>.+)$")]
[ShellScript(typeof(PowerShellExecutor), "Get-PSDrive -PSProvider FileSystem | ForEach-Object {{ $_.Root }}",
    "^(?<Target>.+)$")]
public record GetLogicalDrivesShellMultiScript
    : AttributedShellMultiScript<RawLogicalDrive>;