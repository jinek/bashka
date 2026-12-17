namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "pwd", "^(?<Line>/.*)$")]
[ShellScript(typeof(PowerShellExecutor), "(Get-Location).ProviderPath", "^(?<Line>.+)$")]
public record GetCurrentDirectoryShellMultiScript
    : AttributedShellMultiScript<CurrentDirectoryLine>;