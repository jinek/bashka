using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), "base64 '{0}' && echo", @"^\s*(?<Line>[A-Za-z0-9+/=]+)\s*$")]
[ShellScript(typeof(PowerShellExecutor), "[Convert]::ToBase64String([IO.File]::ReadAllBytes('{1}'))",
    @"^\s*(?<Line>[A-Za-z0-9+/=]+)\s*$")]
public record ReadBase64ShellMultiScript(CatalogPath FullPath) : AttributedShellMultiScript<Base64Line>(
    BashExecutor.EscapeSingleQuoted(FullPath.ToString()),
    PowerShellExecutor.EscapeSingleQuoted(FullPath.ToString()));