using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """mkdir ""{0}"" """)]
public record MkdirMultiScript(CatalogPath FullPath)
    : AttributedShellMultiScript(FullPath);