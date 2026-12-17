using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting;

namespace Bashka.Plugins.Foundation.ShellInteraction;

public static class ShellHelper
{
    internal const string AllowUnsetVariables = "set +u";

    public static ShellScriptAttribute BestMatch(IEnumerable<IScriptExecutor> availableBackends,
        ShellMultiScript shellMultiScript, out IScriptExecutor scriptExecutor)
    {
        IEnumerable<IScriptExecutor> scriptExecutors = availableBackends as IScriptExecutor[] ?? [.. availableBackends];
        foreach (ShellScriptAttribute script in shellMultiScript.Scripts)
        foreach (IScriptExecutor executor in scriptExecutors)
        {
            if (!executor.CanExecuteBackend(script.ExecutorType)) //todo: copypaste 
                continue;

            scriptExecutor = executor;
            return script;
        }

        throw new NotImplementedException("What to do if no executors for this command?");
    }

    /// <summary>
    ///     $PSEdition as the shell prints it: empty in a POSIX shell, which doesn't have it, "Core" in PowerShell 7
    /// </summary>
    /// <exception cref="UserErrorException">The connection is lost</exception>
    internal static string EchoPowerShellEdition(IShellConnection shellConnection)
    {
        string id = Guid.NewGuid().ToString();
        return TextAfter(id, ReadThrough(shellConnection, $"{AllowUnsetVariables}; echo {id}$PSEdition", id).Last());
    }

    /// <summary>
    ///     Output lines of <paramref name="input" /> which wraps <paramref name="script" />: its error lines are
    ///     prefixed with <paramref name="errorId" />, the last line is <paramref name="commandId" /> and the exit code
    /// </summary>
    /// <exception cref="UserErrorException">The script exited with non-zero code, the message is its errors</exception>
    internal static IEnumerable<string> ReadScriptOutput(IShellConnection shellConnection, string script,
        string input, string commandId, string errorId)
    {
        var errors = new List<string>();
        foreach (string line in ReadThrough(shellConnection, input, commandId))
            if (line.Contains(commandId, StringComparison.Ordinal))
            {
                string code = TextAfter(commandId, line);
                if (code != "0")
                    throw new UserErrorException(errors.Count > 0
                        ? string.Join(Environment.NewLine, errors)
                        : $"{script} exited with code {code}");
            }
            else if (line.StartsWith(errorId, StringComparison.Ordinal))
            {
                errors.Add(line[errorId.Length..]);
            }
            else
            {
                yield return line;
            }
    }

    /// <summary>
    ///     Output of <paramref name="input" /> through the line where the shell prints <paramref name="id" />,
    ///     the lines where the connection echoes it are skipped
    /// </summary>
    /// <exception cref="UserErrorException">The output ended before</exception>
    private static IEnumerable<string> ReadThrough(IShellConnection shellConnection, string input, string id)
    {
        byte hit = 0;
        foreach (string line in shellConnection.PrepareExecution(input, string.Empty))
            if (!line.Contains(id, StringComparison.Ordinal))
            {
                yield return line;
            }
            else if (++hit >= shellConnection.MessageIdHitCount)
            {
                yield return line;
                yield break;
            }

        throw new UserErrorException($"Connection to {shellConnection.Title} is lost");
    }

    private static string TextAfter(string id, string line)
    {
        return line[(line.IndexOf(id, StringComparison.Ordinal) + id.Length)..].Trim();
    }
}