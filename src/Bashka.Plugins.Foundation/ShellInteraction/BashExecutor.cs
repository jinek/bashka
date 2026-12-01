using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Surrounding;

namespace Bashka.Plugins.Foundation.ShellInteraction;

public class BashExecutor : IScriptExecutor
{
    public const string BashKey = "bash";

    public IEnumerable<string> PrepareScriptExecution(IShellConnection shellConnection, string script)
    {
        string commandId = Guid.NewGuid().ToString();
        string input = script + " ; echo '" + commandId + "'";

        IEnumerable<string> enumerable = shellConnection.PrepareExecution(input, string.Empty);

        byte hit = 0;
        foreach (string line in enumerable)
            if (line.Contains(commandId))
            {
                hit++;
                if (hit >= shellConnection.MessageIdHitCount)
                    yield break;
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