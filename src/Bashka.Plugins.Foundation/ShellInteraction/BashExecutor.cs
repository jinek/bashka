using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Surrounding;

namespace Bashka.Plugins.Foundation.ShellInteraction;

public class BashExecutor : IScriptExecutor
{
    public const string BashKey = "bash";

    /// <summary>
    ///     Text to put between single quotes, where the shell expands nothing
    /// </summary>
    public static string EscapeSingleQuoted(string text)
    {
        return text.Replace("'", "'\"'\"'", StringComparison.Ordinal);
    }

    /// <exception cref="UserErrorException">The script exited with non-zero code, the message is its stderr</exception>
    public IEnumerable<string> PrepareScriptExecution(IShellConnection shellConnection, string script)
    {
        string commandId = Guid.NewGuid().ToString();
        string errorId = Guid.NewGuid().ToString();
        string input =
            $$"""{ {{script}} ; } 2>"${__bashka_stderr:=$(mktemp)}"; __bashka_code=$?; while IFS= read -r __bashka_line || [ -n "$__bashka_line" ]; do echo "{{errorId}}$__bashka_line"; done < "$__bashka_stderr"; echo "{{commandId}} $__bashka_code" """;

        return ShellHelper.ReadScriptOutput(shellConnection, script, input, commandId, errorId);
    }

    public bool CanExecute(IShellConnection shellConnection)
    {
        return ShellHelper.EchoPowerShellEdition(shellConnection).Length == 0;
    }

    public bool CanExecuteBackend(Type scriptExecutorType)
    {
        return GetType().IsAssignableTo(scriptExecutorType);
    }
}