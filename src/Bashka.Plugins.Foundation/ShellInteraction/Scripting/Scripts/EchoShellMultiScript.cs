namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "echo '{0}'")]
[ShellScript(typeof(PowerShellExecutor), "Write-Output '{1}'")]
public record EchoShellMultiScript(string Text) : AttributedShellMultiScript(
    BashExecutor.EscapeSingleQuoted(Text),
    PowerShellExecutor.EscapeSingleQuoted(Text));