using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), @"cd ""{0}""")]
[ShellScript(typeof(PowerShellExecutor), "Set-Location -LiteralPath '{0}'")]
public record ChangeDirectoryShellMultiScript(CatalogPath Path)
    : AttributedShellMultiScript(Path);