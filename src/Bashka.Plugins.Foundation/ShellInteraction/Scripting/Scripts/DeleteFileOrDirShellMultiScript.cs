using Bashka.Helpers;

namespace Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;

[ShellScript(typeof(BashExecutor), """rm {0} -- '{1}'""")]
public record DeleteFileOrDirShellMultiScript(bool IsDirectory, CatalogPath FullPath) : AttributedShellMultiScript(
    IsDirectory ? "-r " : "",
    FullPath.ToString().Replace("'", "'\"'\"'"));