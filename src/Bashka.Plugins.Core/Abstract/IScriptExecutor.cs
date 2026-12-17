namespace Bashka.Plugins.Core.Abstract;

public interface IScriptExecutor
{
    bool CanExecute(IShellConnection shellConnection);

    IEnumerable<string> PrepareScriptExecution(IShellConnection shellConnection, string script);
    bool CanExecuteBackend(Type scriptExecutorType);
}