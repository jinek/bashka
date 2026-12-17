using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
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

    /// <summary>
    ///     <see cref="ShellStream" /> of the login shell or <see cref="SshCommand" /> running PowerShell instead of it
    /// </summary>
    private IDisposable? _shell;

    private Stream _shellInput = Stream.Null;
    private StreamReader _shellOutput = StreamReader.Null;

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
        _shell?.Dispose();
        _client?.Dispose();
        _sftpClient?.Dispose();
    }

    public IEnumerable<string> PrepareExecution(string command, string parameter)
    {
        string input = command + " " + parameter;

        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            CancellationToken cancellationToken = WorkerTaskFactory.CurrentCancellationToken;
            IDisposable shell = OpenShell(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                throw new UserCancelException();
            using CancellationTokenRegistration registration = cancellationToken.Register(shell.Dispose);

            Debug.WriteLine("> " + input);
            TryWriteLine(_shellInput, input);

            while (_shellOutput.ReadLine() is { } line)
            {
                Debug.WriteLine("< " + line);
                yield return line;
            }

            if (cancellationToken.IsCancellationRequested)
                throw new UserCancelException();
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

    private IDisposable OpenShell(CancellationToken cancellationToken)
    {
        // the stream the shell writes to is closed together with its channel
        if (_shell != null && _shellOutput.BaseStream.CanWrite && _client is { IsConnected: true })
            return _shell;

        _shell?.Dispose();
        _shell = null;
        if (_client is not { IsConnected: true })
        {
            _client?.Dispose();
            _client = Connect(cancellationToken);
        }

        try
        {
            return _shell = StartShell(_client, cancellationToken);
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

    private IDisposable StartShell(SshClient client, CancellationToken cancellationToken)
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

        // the login shell prints the message of the day before it reads commands.
        // $PSEdition is not set in a POSIX shell, cmd.exe and PowerShell print something after the id
        string greetingEnd = Guid.NewGuid().ToString();
        TryWriteLine(shellStream, ShellHelper.AllowUnsetVariables);
        TryWriteLine(shellStream, $"echo {greetingEnd}$PSEdition");
        string? lastLine = null;
        using (cancellationToken.Register(shellStream.Dispose))
        {
            while (shellStream.ReadLine(client.ConnectionInfo.Timeout) is { } line)
            {
                if (line == greetingEnd)
                {
                    _shellInput = shellStream;
                    _shellOutput = new StreamReader(shellStream, Encoding.UTF8);
                    return shellStream;
                }

                if (line.StartsWith(greetingEnd, StringComparison.Ordinal))
                {
                    shellStream.Dispose();
                    return StartPowerShell(client, cancellationToken);
                }

                lastLine = line;
            }
        }

        if (cancellationToken.IsCancellationRequested)
            throw new UserCancelException();
        string problem = shellStream.CanWrite ? "does not respond" : $"has exited: {lastLine}";
        shellStream.Dispose();
        throw new UserErrorException($"Shell of {Title} {problem}");
    }

    /// <summary>
    ///     Instead of a login shell which is not a POSIX one, like cmd.exe of Windows: it prints prompts and echoes
    ///     commands
    /// </summary>
    private SshCommand StartPowerShell(SshClient client, CancellationToken cancellationToken)
    {
        string error = string.Empty;
        foreach (string executable in PowerShellExecutor.Executables)
        {
            SshCommand command = client.CreateCommand(executable + " " + PowerShellExecutor.Arguments);
            Stream input;
            try
            {
                // its end is read from the output, so the failure of the task is only observed
                _ = command.ExecuteAsync(cancellationToken)
                    .ContinueWith(execution => execution.Exception, TaskScheduler.Default);
                input = command.CreateInputStream();
            }
            catch (SshException exception)
            {
                command.Dispose();
                throw new UserErrorException($"Could not start {executable} on {Title}: {exception.Message}");
            }
            catch (InvalidOperationException)
            {
                // it has exited already
                input = Stream.Null;
            }

            var output = new StreamReader(command.OutputStream, Encoding.UTF8);
            string started = Guid.NewGuid().ToString();
            using (var answering = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                bool ready = false;
                using (answering.Token.Register(command.Dispose))
                {
                    answering.CancelAfter(client.ConnectionInfo.Timeout);
                    TryWriteLine(input, "echo " + started);
                    while (!ready && output.ReadLine() is { } line)
                        ready = line == started;
                }

                if (cancellationToken.IsCancellationRequested)
                    throw new UserCancelException();
                if (answering.IsCancellationRequested)
                    throw new UserErrorException($"{executable} on {Title} does not respond");
                if (ready)
                {
                    _shellInput = input;
                    _shellOutput = output;
                    return command;
                }
            }

            // e.g. it's not installed, then the shell running it says so
            error = command.Error.Trim();
            command.Dispose();
        }

        throw new UserErrorException(
            $"{string.Join(" or ", PowerShellExecutor.Executables)} must be installed on {Title}: {error}");
    }

    /// <summary>
    ///     Writing fails when the shell is closed, then reading returns nothing and the missing output reports it
    /// </summary>
    private static void TryWriteLine(Stream stream, string line)
    {
        try
        {
            stream.Write(Encoding.UTF8.GetBytes(line + "\n"));
            stream.Flush();
        }
        catch (ObjectDisposedException)
        {
        }
        catch (SshException)
        {
        }
    }
}