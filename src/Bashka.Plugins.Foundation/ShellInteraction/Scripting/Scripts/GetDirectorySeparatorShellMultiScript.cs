namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "echo /", "^(?<Line>/)$")]
[ShellScript(typeof(PowerShellExecutor), "[IO.Path]::DirectorySeparatorChar", @"^(?<Line>[/\\])$")]
public record GetDirectorySeparatorShellMultiScript
    : AttributedShellMultiScript<DirectorySeparatorLine>;