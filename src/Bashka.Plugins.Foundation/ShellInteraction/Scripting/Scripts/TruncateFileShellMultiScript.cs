using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """: > "{0}" """)]
public record TruncateFileShellMultiScript(CatalogPath FullPath)
    : AttributedShellMultiScript(FullPath);