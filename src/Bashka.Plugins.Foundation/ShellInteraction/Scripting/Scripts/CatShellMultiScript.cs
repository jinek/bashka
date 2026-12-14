using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """cat "{0}" && echo""", @"^(?<Line>.*)$")]
public record CatShellMultiScript(CatalogPath FullPath)
    : AttributedShellMultiScript<CatLine>(FullPath);