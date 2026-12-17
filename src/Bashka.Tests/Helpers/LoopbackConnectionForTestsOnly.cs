using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Foundation.ShellInteraction;

namespace Bashka.Tests.Helpers;

/// <summary>
///     Local shell which Bashka treats as a remote connection, so tests cover the remote file paths without an SSH
///     server
/// </summary>
internal sealed class LoopbackConnectionForTestsOnly(LocalSystemShellConnection shell) : IShellConnection, IDisposable
{
    public void Dispose()
    {
        shell.Dispose();
    }

    public string Title => "Loopback";
    public byte MessageIdHitCount => shell.MessageIdHitCount;

    public IEnumerable<string> PrepareExecution(string command, string parameter)
    {
        return shell.PrepareExecution(command, parameter);
    }

    public bool IsEquivalentTo(object another)
    {
        return ReferenceEquals(this, another);
    }
}