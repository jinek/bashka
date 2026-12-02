using System.Diagnostics;
using System.Net.Sockets;
using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.Worker.Schedulers;
using Renci.SshNet;
using Renci.SshNet.Common;

namespace Bashka.Plugins.Foundation.ShellInteraction;

/// <summary>
///     Warning! This is half AI-generated
/// </summary>
internal sealed class SshShellConnection : IShellConnection, IDisposable
{
    private static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(30);

    private readonly object _lock = new();
    private readonly SshConnectionSettings _settings;
    private SshClient? _client;
    private bool _disposed;
    private SftpClient? _sftpClient;
    private ShellStream? _shellStream;

    /// <exception cref="UserErrorException">Connection or authentication failed</exception>
    public SshShellConnection(SshConnectionSettings settings, CancellationToken cancellationToken)
    {
        _settings = settings;
        try
        {
            OpenShell(cancellationToken);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _shellStream?.Dispose();
        _client?.Dispose();
        _sftpClient?.Dispose();
    }

    public IEnumerable<string> PrepareExecution(string command, string parameter)
    {
        string input = command + " " + parameter;

        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ShellStream shellStream = OpenShell(CancellationToken.None);

            CancellationToken cancellationToken = WorkerTaskFactory.CurrentCancellationToken;
            if (cancellationToken.IsCancellationRequested)
                throw new UserCancelException();
            using CancellationTokenRegistration registration = cancellationToken.Register(shellStream.Dispose);

            Debug.WriteLine("> " + input);
            TryWriteLine(shellStream, input);

            while (shellStream.ReadLine() is { } line)
            {
                Debug.WriteLine("< " + line);
                yield return line;
            }

            if (cancellationToken.IsCancellationRequested)
                throw new UserCancelException();
        }
    }

    /// <exception cref="UserErrorException">Connection failed or the file can't be opened</exception>
    public Stream OpenRead(string path)
    {
        SftpClient sftpClient;
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_sftpClient is not { IsConnected: true })
            {
                _sftpClient?.Dispose();
                _sftpClient = null;
                var client = new SftpClient(_settings.ToConnectionInfo()) { KeepAliveInterval = KeepAliveInterval };
                _sftpClient = Connect(client, WorkerTaskFactory.CurrentCancellationToken);
            }

            sftpClient = _sftpClient;
        }

        try
        {
            return sftpClient.OpenRead(path);
        }
        catch (SshException exception)
        {
            throw new UserErrorException($"Could not read {path} on {Title}: {exception.Message}");
        }
    }

    public string Title => _settings.Host + ":" + _settings.Port;
    public byte MessageIdHitCount => 1;

    public bool IsEquivalentTo(object another)
    {
        // a file of one user can be not accessible by another one, so they can't run commands for each other
        return another is SshShellConnection anotherSshShellConnection
               && string.Equals(anotherSshShellConnection._settings.Host, _settings.Host,
                   StringComparison.OrdinalIgnoreCase)
               && anotherSshShellConnection._settings.Port == _settings.Port
               && anotherSshShellConnection._settings.Username == _settings.Username;
    }

    private ShellStream OpenShell(CancellationToken cancellationToken)
    {
        if (_shellStream is { CanWrite: true } && _client is { IsConnected: true })
            return _shellStream;

        _shellStream?.Dispose();
        _shellStream = null;
        if (_client is not { IsConnected: true })
        {
            _client?.Dispose();
            _client = Connect(cancellationToken);
        }

        try
        {
            return _shellStream = StartShell(_client);
        }
        catch (UserErrorException)
        {
            // the server does not respond, so it's connected anew next time
            _client.Dispose();
            _client = null;
            throw;
        }
    }

    private SshClient Connect(CancellationToken cancellationToken)
    {
        return Connect(new SshClient(_settings.ToConnectionInfo()) { KeepAliveInterval = KeepAliveInterval },
            cancellationToken);
    }

    private TClient Connect<TClient>(TClient client, CancellationToken cancellationToken) where TClient : BaseClient
    {
        try
        {
            client.ConnectAsync(cancellationToken).GetAwaiter().GetResult();
            return client;
        }
        catch (OperationCanceledException)
        {
            client.Dispose();
            throw new UserCancelException();
        }
        catch (SshAuthenticationException exception)
        {
            client.Dispose();
            throw new UserErrorException($"Could not log in to {Title} as {_settings.Username}: {exception.Message}");
        }
        catch (SshException exception)
        {
            client.Dispose();
            throw new UserErrorException($"Could not connect to {Title}: {exception.Message}");
        }
        catch (SocketException exception)
        {
            client.Dispose();
            throw new UserErrorException($"Could not connect to {Title}: {exception.Message}");
        }
    }

    private ShellStream StartShell(SshClient client)
    {
        ShellStream shellStream;
        try
        {
            shellStream = client.CreateShellStreamNoTerminal();
        }
        catch (SshException exception)
        {
            throw new UserErrorException($"Could not start a shell on {Title}: {exception.Message}");
        }

        // a broken connection is only reported, the stream would wait for the output forever
        // ReSharper disable once AccessToDisposedClosure I guess it throws
        shellStream.ErrorOccurred += (_, _) => shellStream.Dispose();

        // the login shell prints the message of the day before it reads commands
        string greetingEnd = Guid.NewGuid().ToString();
        TryWriteLine(shellStream, "echo " + greetingEnd);
        string? lastLine = null;
        while (shellStream.ReadLine(client.ConnectionInfo.Timeout) is { } line)
        {
            if (line == greetingEnd)
                return shellStream;
            lastLine = line;
        }

        string problem = shellStream.CanWrite ? "does not respond" : $"has exited: {lastLine}";
        shellStream.Dispose();
        throw new UserErrorException($"Shell of {Title} {problem}");
    }

    /// <summary>
    ///     Writing fails when the shell is closed, then reading returns nothing and the missing output reports it
    /// </summary>
    private static void TryWriteLine(ShellStream shellStream, string line)
    {
        try
        {
            shellStream.WriteLine(line);
        }
        catch (ObjectDisposedException)
        {
        }
        catch (SshException)
        {
        }
    }
}