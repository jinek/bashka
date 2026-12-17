namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "xdg-open '{0}'")]
[ShellScript(typeof(PowerShellExecutor), "Invoke-Item -LiteralPath '{1}'")]
public record ShellExecuteMultiScript : AttributedShellMultiScript
{
    // ReSharper disable once ConvertToPrimaryConstructor // stupid situation
    public ShellExecuteMultiScript(string fileNameWithExtension) : base(
        BashExecutor.EscapeSingleQuoted(fileNameWithExtension),
        PowerShellExecutor.EscapeSingleQuoted(fileNameWithExtension))
    {
    }
}