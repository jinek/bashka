//DUPFINDER_ignore

using System.Text;
using System.Text.RegularExpressions;
using Autofac;
using Avalonia.Input;
using Avalonia.Threading;
using Bashka.Helpers;
using Bashka.Launcher;
using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.Orthodox;
using Bashka.Plugins.Foundation;
using Bashka.Plugins.Foundation.FileSystem;
using Bashka.Plugins.Foundation.ShellInteraction;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;
using Bashka.Tests.Helpers;

namespace Bashka.Tests.E2E;

[TestFixture]
public class RemoteConnectionTests : BashkaAppTestBase
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private static OrthodoxCommander Commander => MainWindow.Scope.Resolve<OrthodoxCommander>();

    [Test]
    public async Task MisconfiguredConnectionsAreListedAndExplainedWithoutLeavingThePanel()
    {
        await UITest.WaitNoText("Processing");
        string prefix = $"Bad{Guid.NewGuid():N}"[..11];
        (string Name, string? Content, string Extension, string Problem)[] connections =
        [
            ("Unreadable", "garbage\n", "not configured", "line 1 is not 'Key = Value': garbage"),
            ("NoHost", null, "not configured", $"Host is not set in connection {prefix}NoHost, edit it with F4"),
            ("BadPort", "[connection]\nhost = localhost\nport = abc\nusername = me\n", "not configured",
                "Port must be a number from 1 to 65535, not 'abc'"),
            ("Refused", "[Connection]\nHost = 127.0.0.1\nPort = 1\nUsername = me\n", "127.0.0.1:1",
                "Could not connect to 127.0.0.1:1")
        ];

        string ConnectionFile(string name)
        {
            return Path.Combine(ConnectionsCatalog.ConnectionsDirectory, prefix + name + ".ini");
        }

        try
        {
            Directory.CreateDirectory(ConnectionsCatalog.ConnectionsDirectory);
            foreach ((string name, string? content, _, _) in connections)
                if (content == null) SshConnectionSettings.CreateDefault(ConnectionFile(name));
                else await File.WriteAllTextAsync(ConnectionFile(name), content);

            ConnectionsCatalog catalog = null!;
            var execution = Task.CompletedTask;
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                catalog = MainWindow.Scope.Resolve<ConnectionsCatalog>();
                execution = catalog.ReloadAsync();
            });
            await execution.WaitAsync(Timeout);

            IPanel panel = LeftPanel;
            var switchConnection = MainWindow.Scope.Resolve<SwitchConnectionCommand>();
            foreach ((string name, _, string extension, string problem) in connections)
            {
                SwitchConnectionEntry entry = catalog.Children.OfType<SwitchConnectionEntry>()
                    .Single(connection => connection.Name == prefix + name);
                Assert.That(entry.Extension, Is.EqualTo(extension), name);

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    execution = switchConnection.ExecuteAsync(
                        new CommandExecutionContext([entry], catalog, panel, Commander, Commander.RightPanel));
                });
                Assert.That(Assert.ThrowsAsync<UserErrorException>(() => execution.WaitAsync(Timeout))!.Message,
                    Does.Contain(problem), name);
                Assert.That(LeftPanel, Is.SameAs(panel), $"{name}: the panel stays on its connection");
            }

            // the same from the panel: the problem is shown and the catalog of connections stays open
            await Dispatcher.UIThread.InvokeAsync(() =>
                LeftPanel.SelectedRoot = LeftPanel.Roots.Single(entry => entry.Name == "SSH"));
            await UITest.WaitText($"{prefix}NoHost +not configured");
            await QuickSearchAndOpen(prefix + "NoHost");
            await UITest.WaitText($"Host is not set in connection {prefix}NoHost");
            await UITest.KeyInput(Key.Escape);
            await UITest.WaitNoText("Host is not set");
            Assert.That(LeftPanel.CurrentCatalog, Is.TypeOf<ConnectionsCatalog>());
        }
        finally
        {
            foreach ((string name, _, _, _) in connections)
                File.Delete(ConnectionFile(name));
        }
    }

    [Test]
    public async Task RemoteFileIsEditedInLocalCopyWhichIsUploadedWhenSaved()
    {
        if (!File.Exists("/usr/bin/nano")) Assert.Ignore("nano is required for this scenario.");
        await UITest.WaitNoText("Processing");
        // a substitution after a quote, it would run if the paths were not escaped
        string directory = Path.Combine(Path.GetTempPath(), $"Bashka.Remote.{Guid.NewGuid():N} don't $(throw)");
        Directory.CreateDirectory(directory);
        string notes = Path.Combine(directory, "notes with spaces.txt");
        string readOnly = Path.Combine(directory, "read only.txt");
        using ILifetimeScope scope = MainWindow.Scope.BeginLifetimeScope(builder =>
            builder.RegisterInstance(new TextEditorSettings { Editor = "nano" }));
        try
        {
            await File.WriteAllTextAsync(notes, "first line\n\nthird line\n");
            await File.WriteAllTextAsync(readOnly, "protected\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(readOnly,
                    UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            var connection = new LoopbackConnectionForTestsOnly(new LocalSystemShellConnection());
            // a profile may make an unset variable an error
            _ = new BashExecutor().PrepareScriptExecution(connection, "set -u").ToArray();
            FileSystemCatalog catalog = await OpenLeftPanel(connection, directory);
            Assert.That(catalog.ShellSession.AvailableBackends!.Select(backend => backend.GetType()),
                Is.EqualTo(new[] { typeof(BashExecutor) }),
                "the shell is recognized by what it answers, also when an unset variable is an error");
            Assert.That(Assert.Throws<UserErrorException>(() => _ = new BashExecutor().PrepareScriptExecution(
                        catalog.ShellSession.ShellConnection, "echo problem >&2; printf unterminated >&2; false")
                    .ToArray())!
                .Message, Is.EqualTo("problem" + Environment.NewLine + "unterminated"));
            var edit = scope.Resolve<EditFileCommand>();

            string[] copiesBefore = TemporaryCopies();
            Task execution = await Execute(edit, catalog, "notes with spaces.txt");
            await UITest.WaitText("GNU nano");
            await UITest.WaitText("third line");
            string copy = TemporaryCopies().Except(copiesBefore).Single();
            Assert.That(File.Exists(Path.Combine(copy, "notes with spaces.txt")), "editor works with a local copy");
            await UITest.StringInput("edited ");
            await SaveAndExitNano();
            await execution.WaitAsync(Timeout);
            Assert.That(await File.ReadAllTextAsync(notes), Is.EqualTo("edited first line\n\nthird line\n"));
            Assert.That(Directory.Exists(copy), Is.False, "uploaded copy is deleted");

            await UITest.WaitNoText("GNU nano");
            execution = await Execute(edit, catalog, "notes with spaces.txt");
            await UITest.WaitText("GNU nano");
            await File.WriteAllTextAsync(notes, "changed on the server\n");
            await UITest.KeyInput(Key.X, RawInputModifiers.Control);
            await execution.WaitAsync(Timeout);
            Assert.That(await File.ReadAllTextAsync(notes), Is.EqualTo("changed on the server\n"),
                "closing the editor without saving uploads nothing");
            Assert.That(TemporaryCopies(), Is.EquivalentTo(copiesBefore), "not saved copy is deleted");

            await UITest.WaitNoText("GNU nano");
            execution = await Execute(edit, catalog, "notes with spaces.txt");
            await UITest.WaitText("changed on the server");
            await File.WriteAllTextAsync(notes, "changed again on the server\n");
            await SaveAndExitNano();
            await execution.WaitAsync(Timeout);
            Assert.That(await File.ReadAllTextAsync(notes), Is.EqualTo("changed on the server\n"),
                "saving without changes overwrites changes made on the server meanwhile");
            Assert.That(TemporaryCopies(), Is.EquivalentTo(copiesBefore), "uploaded copy is deleted");

            await UITest.WaitNoText("GNU nano");
            Assert.That(Assert.ThrowsAsync<UserErrorException>(async () =>
                    await Execute(scope.Resolve<ShellExecuteCommand>(), catalog, "notes with spaces.txt"))!.Message,
                Does.Contain("can't be opened"), "programs of a server have no display to open a file");

            // root writes read-only files too
            if (Environment.IsPrivilegedProcess) return;
            execution = await Execute(edit, catalog, "read only.txt");
            await UITest.WaitText("GNU nano");
            await UITest.WaitText("protected");
            await UITest.StringInput("changed ");
            await SaveAndExitNano();
            string message = Assert.ThrowsAsync<UserErrorException>(() => execution.WaitAsync(Timeout))!.Message;
            Assert.That(message, Does.Contain("Permission denied"));
            string keptCopy = message[(message.IndexOf("kept: ", StringComparison.Ordinal) + "kept: ".Length)..];
            Assert.That(await File.ReadAllTextAsync(keptCopy), Is.EqualTo("changed protected\n"),
                "changes are not lost when they can't be uploaded");
            Assert.That(await File.ReadAllTextAsync(readOnly), Is.EqualTo("protected\n"));
            Directory.Delete(Path.GetDirectoryName(keptCopy)!, true);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>
    ///     Connects to a real server given by BASHKA_TEST_SSH_HOST, BASHKA_TEST_SSH_PORT (22 when empty),
    ///     BASHKA_TEST_SSH_USER and BASHKA_TEST_SSH_PASSWORD
    /// </summary>
    [Test]
    public async Task SshServerIsBrowsedEditedAndReconnectedAfterConnectionLoss()
    {
        string? host = Environment.GetEnvironmentVariable("BASHKA_TEST_SSH_HOST");
        if (string.IsNullOrEmpty(host)) Assert.Ignore("BASHKA_TEST_SSH_HOST is not set.");
        if (!File.Exists("/usr/bin/nano")) Assert.Ignore("nano is required for this scenario.");
        string port = Environment.GetEnvironmentVariable("BASHKA_TEST_SSH_PORT") is { Length: > 0 } value
            ? value
            : "22";
        await UITest.WaitNoText("Processing");
        string name = $"Ssh{Guid.NewGuid():N}"[..11];
        string sandbox = $"Bashka.Ssh.{Guid.NewGuid():N}";
        string connectionFile = Path.Combine(ConnectionsCatalog.ConnectionsDirectory, name + ".ini");
        string localDirectory = Path.Combine(Path.GetTempPath(), $"Bashka.Local.{Guid.NewGuid():N}");
        byte[] binary = [.. Enumerable.Range(0, 100_000).Select(index => (byte)(index * 7 % 256))];
        bool sandboxExists = false;
        try
        {
            Directory.CreateDirectory(localDirectory);
            await File.WriteAllBytesAsync(Path.Combine(localDirectory, "local file.bin"), binary);
            await File.WriteAllTextAsync(Path.Combine(localDirectory, "text.txt"), "remote text\n");
            Directory.CreateDirectory(ConnectionsCatalog.ConnectionsDirectory);
            await File.WriteAllTextAsync(connectionFile, $"""
                                                          [Connection]
                                                          Host = {host}
                                                          Port = {port}
                                                          Username = {Environment.GetEnvironmentVariable("BASHKA_TEST_SSH_USER")}
                                                          Password = {Environment.GetEnvironmentVariable("BASHKA_TEST_SSH_PASSWORD")}
                                                          """);

            // connecting from the catalog of connections
            await UITest.WaitBuffer(_ => LeftPanel.Roots.Any(), "Roots are not loaded");
            await Dispatcher.UIThread.InvokeAsync(() =>
                LeftPanel.SelectedRoot = LeftPanel.Roots.Single(entry => entry.Name == "SSH"));
            await UITest.WaitText($"{name} +{host}:{port}");
            await QuickSearchAndOpen(name);
            await UITest.WaitBuffer(_ => LeftPanel.ShellConnection.Title == $"{host}:{port}" &&
                                         LeftPanel.CurrentCatalog is FileSystemCatalog { Children: var children } &&
                                         children.Any(),
                "Left panel is not connected to the server");
            IShellConnection connection = LeftPanel.ShellConnection;
            var remote = (FileSystemCatalog)LeftPanel.CurrentCatalog!;
            await UITest.WaitBuffer(_ => LeftPanel.Roots.Any(entry => entry.Name == "Reconnect to local system..."),
                "Roots of the server are not loaded");
            Assert.That(LeftPanel.Roots.OfType<FavoriteEntry>(), Is.Empty, "local favorites are not on the server");

            await UITest.KeyInput(Key.F7);
            await UITest.StringInput(sandbox);
            await UITest.KeyInput(Key.Enter);
            await UITest.WaitText(sandbox);
            sandboxExists = true;
            await QuickSearchAndOpen(sandbox);
            await UITest.WaitBuffer(_ => remote.CurrentPath?.Name == sandbox, "Sandbox is not opened");

            // the server is another connection, so files are copied by streams
            await NavigateRightPanel(localDirectory);
            await UITest.KeyInput(Key.Tab);
            await QuickSearchAndSelect("local");
            await UITest.KeyInput(Key.F5);
            await UITest.WaitText("Enter file name");
            await UITest.KeyInput(Key.A, RawInputModifiers.Control);
            await UITest.StringInput("uploaded file.bin");
            await UITest.KeyInput(Key.Enter);
            await UITest.WaitBuffer(_ => remote.Children.Any(entry => entry.Name == "uploaded file.bin"),
                "File is not uploaded");
            Assert.That(Read(remote, "uploaded file.bin"), Is.EqualTo(binary));

            await QuickSearchAndSelect("text");
            await UITest.KeyInput(Key.F5);
            await UITest.WaitText("Enter file name");
            await UITest.KeyInput(Key.Enter);
            await UITest.WaitBuffer(_ => remote.Children.Any(entry => entry.Name == "text.txt"), "File is not copied");

            using ILifetimeScope scope = MainWindow.Scope.BeginLifetimeScope(builder =>
                builder.RegisterInstance(new TextEditorSettings { Editor = "nano" }));
            Task execution = await Execute(scope.Resolve<EditFileCommand>(), remote, "text.txt");
            await UITest.WaitText("GNU nano");
            await UITest.WaitText("remote text");
            await UITest.StringInput("edited ");
            await SaveAndExitNano();
            await execution.WaitAsync(Timeout);
            Assert.That(Read(remote, "text.txt"), Is.EqualTo("edited remote text\n"u8.ToArray()));

            await UITest.KeyInput(Key.Tab);
            await QuickSearchAndSelect("uploaded");
            await UITest.KeyInput(Key.F5);
            await UITest.WaitText("Enter file name");
            await UITest.KeyInput(Key.A, RawInputModifiers.Control);
            await UITest.StringInput("downloaded.bin");
            await UITest.KeyInput(Key.Enter);
            string downloaded = Path.Combine(localDirectory, "downloaded.bin");
            await UITest.WaitBuffer(_ => File.Exists(downloaded) && new FileInfo(downloaded).Length == binary.Length,
                "File is not downloaded");
            Assert.That(await File.ReadAllBytesAsync(downloaded), Is.EqualTo(binary));

            // the server closes the connection: the command fails, the next one connects again
            Assert.That(Assert.Throws<UserErrorException>(() =>
                    _ = new BashExecutor().PrepareScriptExecution(connection, "kill -9 $PPID").ToArray())!.Message,
                Does.Contain("is lost"));
            await Dispatcher.UIThread.InvokeAsync(() => { execution = remote.NavigateBack(); });
            await execution.WaitAsync(Timeout);
            Entry sandboxEntry = remote.Children.Single(entry => entry.Name == sandbox);

            await Dispatcher.UIThread.InvokeAsync(() => LeftPanel.SelectedEntry = sandboxEntry);
            await UITest.KeyInput(Key.F8);
            await UITest.WaitText($"delete {sandbox}");
            await UITest.KeyInput(Key.Enter);
            await UITest.WaitText("DELETED");
            sandboxExists = false;

            // back to the local system, the connection to the server is closed
            await Dispatcher.UIThread.InvokeAsync(() => LeftPanel.SelectedRoot =
                LeftPanel.Roots.Single(entry => entry.Name == "Reconnect to local system..."));
            await UITest.WaitBuffer(_ => LeftPanel.ShellConnection is LocalSystemShellConnection,
                "Left panel is not on the local system");
            Assert.Throws<ObjectDisposedException>(() =>
                _ = connection.PrepareExecution("true", string.Empty).ToArray());
        }
        finally
        {
            try
            {
                if (sandboxExists)
                    await RemoveRemoteDirectory(connectionFile, new BashExecutor(), $"rm -r -- '{sandbox}'");
            }
            finally
            {
                File.Delete(connectionFile);
                Directory.Delete(localDirectory, true);
            }
        }
    }

    /// <summary>
    ///     Windows server whose login shell is cmd.exe,
    ///     BASHKA_TEST_WINDOWS_SSH_CONNECTION is the path of its connection file
    /// </summary>
    [Test]
    public async Task WindowsServerIsBrowsedAndEditedThroughPowerShell()
    {
        string settings = Environment.GetEnvironmentVariable("BASHKA_TEST_WINDOWS_SSH_CONNECTION") ?? string.Empty;
        if (settings.Length == 0) Assert.Ignore("BASHKA_TEST_WINDOWS_SSH_CONNECTION is not set.");
        await UITest.WaitNoText("Processing");
        string name = $"Win{Guid.NewGuid():N}"[..11];
        string connectionFile = Path.Combine(ConnectionsCatalog.ConnectionsDirectory, name + ".ini");
        // a subexpression after quotes, it would run if the paths were not escaped
        string sandbox = $"Bashka.Windows.{Guid.NewGuid():N}"[..23] + " don't $(throw) won’t";
        const string unicode = "Ünïcødé ж.txt";
        byte[] binary = [.. Enumerable.Range(0, 100_000).Select(index => (byte)(index * 7 % 256))];
        bool sandboxExists = false;
        try
        {
            Directory.CreateDirectory(ConnectionsCatalog.ConnectionsDirectory);
            File.Copy(settings, connectionFile);

            await UITest.WaitBuffer(_ => LeftPanel.Roots.Any(), "Roots are not loaded");
            await Dispatcher.UIThread.InvokeAsync(() =>
                LeftPanel.SelectedRoot = LeftPanel.Roots.Single(entry => entry.Name == "SSH"));
            await UITest.WaitText(name);
            await QuickSearchAndOpen(name);
            await UITest.WaitBuffer(_ => LeftPanel.ShellConnection is not LocalSystemShellConnection &&
                                         LeftPanel.CurrentCatalog is FileSystemCatalog { Children: var children } &&
                                         children.Any(),
                "Left panel is not connected to the server");
            IShellConnection connection = LeftPanel.ShellConnection;
            var remote = (FileSystemCatalog)LeftPanel.CurrentCatalog!;
            ShellSession session = remote.ShellSession;
            Assert.That(session.AvailableBackends!.Select(backend => backend.GetType()),
                Is.EqualTo(new[] { typeof(PowerShellExecutor) }), "cmd.exe is replaced by PowerShell");
            Assert.That(remote.PathStyle, Is.EqualTo(PathStyle.Windows));
            CatalogPath home = remote.CurrentPath!;
            string drive = home.ToString()[..3];
            Assert.That(drive, Does.Match(@"^[A-Za-z]:\\$"));
            await UITest.WaitBuffer(_ => LeftPanel.Roots.Any(entry => entry.Name == drive),
                "Drives of the server are not listed");

            await UITest.KeyInput(Key.F7);
            await UITest.StringInput(sandbox);
            await UITest.KeyInput(Key.Enter);
            await UITest.WaitText(Regex.Escape(sandbox));
            sandboxExists = true;
            CatalogPath path = home / sandbox;
            await QuickSearchAndOpen(sandbox);
            await UITest.WaitBuffer(_ => remote.CurrentPath == path, "Sandbox is not opened");

            await Task.Run(() =>
            {
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes("unicode ж\n")))
                {
                    remote.WriteStream(path / unicode, stream);
                }

                using (var stream = new MemoryStream(binary))
                {
                    remote.WriteStream(path / "binary.bin", stream);
                }

                Assert.That(Read(remote, "binary.bin"), Is.EqualTo(binary));
                Assert.That(session.PrepareQuery(new CatShellMultiScript(path / unicode)).Select(line => line.Line),
                    Is.EqualTo(new[] { "unicode ж" }));

                session.ExecuteNonQuery(new MkdirMultiScript(path / "sub"));
                session.ExecuteNonQuery(new CopyFileMultiScript(path / unicode, path / "copy.txt"));
                session.ExecuteNonQuery(new MoveFileMultiScript(path / "copy.txt", path / "sub"));
                session.ExecuteNonQuery(new CopyFileMultiScript(path / "sub", path / "sub copy"));
                Assert.That(session.PrepareQuery(new CatShellMultiScript(path / "sub copy" / "copy.txt"))
                        .Select(line => line.Line), Is.EqualTo(new[] { "unicode ж" }),
                    "a directory is copied with its content");
                session.ExecuteNonQuery(new TouchFileMultiScript(path / "empty"));
                session.ExecuteNonQuery(new MoveFileMultiScript(path / "empty", path / "sub copy" / "copy.txt"));
                Assert.That(session.PrepareQuery(new CatShellMultiScript(path / "sub copy" / "copy.txt")), Is.Empty,
                    "a moved file replaces the one of its name");
                session.ExecuteNonQuery(new TouchFileMultiScript(path / "touched"));
                _ = new PowerShellExecutor().PrepareScriptExecution(connection,
                    $"[IO.File]::SetAttributes('{Escaped(path / "touched")}', 'Hidden, System')").ToArray();
                using (var stream = new MemoryStream("edited\n"u8.ToArray()))
                {
                    remote.WriteStream(path / "touched", stream);
                }

                Assert.That(session.PrepareQuery(new CatShellMultiScript(path / "touched")).Select(line => line.Line),
                    Is.EqualTo(new[] { "edited" }), "hidden and system files are written too");
                Assert.That(Assert.Throws<UserErrorException>(() => session.ExecuteNonQuery(
                        new DeleteFileOrDirShellMultiScript(false, path / "missing")))!.Message,
                    Does.Contain("does not exist"));
                Assert.That(Assert.Throws<UserErrorException>(() => _ = session.PrepareQuery(
                        new ReadBase64ShellMultiScript(path / "missing")).ToArray())!.Message,
                    Does.StartWith("Could not find file"), "the failure of .NET is told as it is");
                Assert.That(Assert.Throws<UserErrorException>(() => _ = new PowerShellExecutor()
                        .PrepareScriptExecution(connection, "cmd /c exit 3").ToArray())!.Message,
                    Does.EndWith("exited with code 3"));

                session.ExecuteNonQuery(new MkdirMultiScript(path / "holder"));
                _ = new PowerShellExecutor().PrepareScriptExecution(connection,
                        $"New-Item -ItemType Junction -Path '{Escaped(path / "holder" / "link")}' " +
                        $"-Target '{Escaped(path / "sub")}'")
                    .ToArray();
                session.ExecuteNonQuery(new DeleteFileOrDirShellMultiScript(true, path / "holder"));
                Assert.That(session.PrepareQuery(new CatShellMultiScript(path / "sub" / "copy.txt"))
                        .Select(line => line.Line), Is.EqualTo(new[] { "unicode ж" }),
                    "the junction is deleted, not the directory it points to");
            });

            var execution = Task.CompletedTask;
            await Dispatcher.UIThread.InvokeAsync(() => { execution = remote.ReloadAsync(); });
            await execution.WaitAsync(Timeout);
            Assert.That(remote.Children.Select(entry => (entry.Name, entry.IsDirectory, entry.Size)), Is.EquivalentTo(
                new[]
                {
                    (unicode, false, 11L), ("binary.bin", false, 100_000L), ("sub", true, 0L), ("sub copy", true, 0L),
                    ("touched", false, 7L)
                }));

            await Dispatcher.UIThread.InvokeAsync(() => { execution = remote.NavigateBack(); });
            await execution.WaitAsync(Timeout);
            Entry sandboxEntry = remote.Children.Single(entry => entry.Name == sandbox);
            await Dispatcher.UIThread.InvokeAsync(() => LeftPanel.SelectedEntry = sandboxEntry);
            await UITest.KeyInput(Key.F8);
            await UITest.WaitText($"delete {Regex.Escape(sandbox)}");
            await UITest.KeyInput(Key.Enter);
            await UITest.WaitText("DELETED");
            sandboxExists = false;
        }
        finally
        {
            try
            {
                if (sandboxExists)
                    await RemoveRemoteDirectory(connectionFile, new PowerShellExecutor(),
                        $"Remove-Item -LiteralPath '{PowerShellExecutor.EscapeSingleQuoted(sandbox)}' -Recurse -Force");
            }
            finally
            {
                File.Delete(connectionFile);
            }
        }

        static string Escaped(CatalogPath path)
        {
            return PowerShellExecutor.EscapeSingleQuoted(path.ToString());
        }
    }

    /// <summary>
    ///     Through a new connection, as the one of the panel may be broken by the failure
    /// </summary>
    private static async Task RemoveRemoteDirectory(string connectionFile, IScriptExecutor executor, string script)
    {
        ConnectionsCatalog catalog = null!;
        var execution = Task.CompletedTask;
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            catalog = MainWindow.Scope.Resolve<ConnectionsCatalog>();
            execution = catalog.ReloadAsync();
        });
        await execution.WaitAsync(Timeout);
        SwitchConnectionEntry entry = catalog.Children.OfType<SwitchConnectionEntry>()
            .Single(connection => connection.FullPath == (CatalogPath)connectionFile);
        await Task.Run(() =>
        {
            IShellConnection connection = entry.ConnectionFactory(CancellationToken.None);
            try
            {
                _ = executor.PrepareScriptExecution(connection, script).ToArray();
            }
            finally
            {
                ((IDisposable)connection).Dispose();
            }
        });
    }

    private static byte[] Read(IReadStreamCatalog catalog, string name)
    {
        using Stream stream = catalog.ReadStream(catalog.CurrentPath! / name);
        using var content = new MemoryStream();
        stream.CopyTo(content);
        return content.ToArray();
    }

    private static string[] TemporaryCopies()
    {
        return Directory.GetDirectories(Path.GetTempPath(), BashkaHelpers.TemporaryDirectoryPrefix + "*")
            .Where(directory => !Path.GetFileName(directory).StartsWith("Bashka.Remote.", StringComparison.Ordinal))
            .ToArray();
    }

    private async Task SaveAndExitNano()
    {
        await UITest.KeyInput(Key.O, RawInputModifiers.Control);
        await UITest.KeyInput(Key.Enter);
        await UITest.KeyInput(Key.X, RawInputModifiers.Control);
    }

    private static async Task<Task> Execute(ICommand command, ICatalog catalog, string name)
    {
        var execution = Task.CompletedTask;
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            Entry entry = catalog.Children.Single(child => child.Name == name);
            execution = command.ExecuteAsync(new CommandExecutionContext([entry], catalog, null, null, null));
        });
        return execution;
    }

    private async Task<FileSystemCatalog> OpenLeftPanel(IShellConnection connection, string directory)
    {
        await Dispatcher.UIThread.InvokeAsync(() => Commander.RecreatePanel(Commander.LeftPanel, connection));
        await UITest.WaitBuffer(_ => LeftPanel.CurrentCatalog is FileSystemCatalog { CurrentPath: not null },
            "Panel is not opened");
        var catalog = (FileSystemCatalog)LeftPanel.CurrentCatalog!;
        var execution = Task.CompletedTask;
        await Dispatcher.UIThread.InvokeAsync(() => { execution = catalog.NavigateAsync((CatalogPath)directory); });
        await execution.WaitAsync(Timeout);
        return catalog;
    }

    private static async Task NavigateRightPanel(string directory)
    {
        var execution = Task.CompletedTask;
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            execution = Commander.RightPanel!.CurrentCatalog!.NavigateAsync((CatalogPath)directory);
        });
        await execution.WaitAsync(Timeout);
    }
}