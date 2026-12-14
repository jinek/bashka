using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Surrounding;

namespace Bashka.Plugins.Foundation.ShellInteraction;

public class BashExecutor : IScriptExecutor
{
    public const string BashKey = "bash";

    /// <exception cref="UserErrorException">The script exited with non-zero code, the message is its stderr</exception>
    public IEnumerable<string> PrepareScriptExecution(IShellConnection shellConnection, string script)
    {
        string commandId = Guid.NewGuid().ToString();
        string errorId = Guid.NewGuid().ToString();
        string input =
            $$"""{ {{script}} ; } 2>"${__bashka_stderr:=$(mktemp)}"; __bashka_code=$?; while IFS= read -r __bashka_line || [ -n "$__bashka_line" ]; do echo "{{errorId}}$__bashka_line"; done < "$__bashka_stderr"; echo "{{commandId}} $__bashka_code" """;

        IEnumerable<string> enumerable = shellConnection.PrepareExecution(input, string.Empty);

        var errors = new List<string>();
        byte hit = 0;
        foreach (string line in enumerable)
            if (line.Contains(commandId))
            {
                hit++;
                if (hit < shellConnection.MessageIdHitCount)
                    continue;

                string code = line[(line.IndexOf(commandId, StringComparison.Ordinal) + commandId.Length)..].Trim();
                if (code != "0")
                    throw new UserErrorException(errors.Count > 0
                        ? string.Join(Environment.NewLine, errors)
                        : $"{script} exited with code {code}");
                yield break;
            }
            else if (line.StartsWith(errorId, StringComparison.Ordinal))
            {
                errors.Add(line[errorId.Length..]);
            }
            else
            {
                yield return line;
            }

        // output ended before the script did
        throw new UserErrorException($"Connection to {shellConnection.Title} is lost");
    }

    public bool CanExecute => true; //todo: check if bash is here

    public bool CanExecuteBackend(Type scriptExecutorType)
    {
        return GetType().IsAssignableTo(scriptExecutorType);
    }
}
