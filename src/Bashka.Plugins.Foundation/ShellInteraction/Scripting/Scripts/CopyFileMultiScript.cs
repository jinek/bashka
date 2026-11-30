using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """cp ""{0}"" ""{1}"" """)]
public record CopyFileMultiScript(CatalogPath SourcePath, CatalogPath DestinationPath)
    : AttributedShellMultiScript(SourcePath, DestinationPath);