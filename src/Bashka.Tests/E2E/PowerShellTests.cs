using Autofac;
using Avalonia.Input;
using Avalonia.Threading;
using Bashka.Helpers;
using Bashka.Launcher;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.Orthodox;
using Bashka.Plugins.Foundation.FileSystem;
using Bashka.Plugins.Foundation.ShellInteraction;
using Bashka.Plugins.Foundation.ShellInteraction.Scripting.Scripts;
using Bashka.Tests.Helpers;

namespace Bashka.Tests.E2E;

/// <summary>
///     The shell of Windows, runs wherever PowerShell is installed
/// </summary>
[TestFixture]
public class PowerShellTests : BashkaAppTestBase
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private static OrthodoxCommander Commander => MainWindow.Scope.Resolve<OrthodoxCommander>();

    [Test]
    public async Task PowerShellIsRecognizedOnAnyConnectionAndItsFilesAreChanged()
    {
        string pwsh = OperatingSystem.IsWindows() ? "pwsh.exe" : "pwsh";
        if (!(Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator)
            .Any(directory => File.Exists(Path.Combine(directory, pwsh))))
            Assert.Ignore("pwsh is required for this scenario.");
        await UITest.WaitNoText("Processing");
        // a subexpression after quotes, it would run if the paths were not escaped
        string directory = Path.Combine(Path.GetTempPath(),
            $"Bashka.Pwsh.{Guid.NewGuid():N} don't $(throw) won’t");
        Directory.CreateDirectory(Path.Combine(directory, "sub"));
        string notes = Path.Combine(directory, "notes with spaces.txt");
        byte[] binary = [.. Enumerable.Range(0, 100_000).Select(index => (byte)(index * 7 % 256))];
        try
        {
            await File.WriteAllTextAsync(notes, "first\nsecond\n");
            await File.WriteAllTextAsync(Path.Combine(directory, "Ünïcødé.txt"), "unicode\n");
            // not the local system connection: the shell is recognized by what it answers
            var connection =
                new LoopbackConnectionForTestsOnly(new LocalSystemShellConnection(PowerShellExecutor.PowerShellKey));
            await Dispatcher.UIThread.InvokeAsync(() => Commander.RecreatePanel(Commander.LeftPanel, connection));
            await UITest.WaitBuffer(_ => LeftPanel.CurrentCatalog is FileSystemCatalog { CurrentPath: not null },
                "Panel is not opened");
            var catalog = (FileSystemCatalog)LeftPanel.CurrentCatalog!;
            CatalogPath path = CatalogPath.FromLocal(directory, PathStyle.Local);
            var execution = Task.CompletedTask;
            await Dispatcher.UIThread.InvokeAsync(() => { execution = catalog.NavigateAsync(path); });
            await execution.WaitAsync(Timeout);

            ShellSession session = catalog.ShellSession;
            Assert.That(session.AvailableBackends!.Select(backend => backend.GetType()),
                Is.EqualTo(new[] { typeof(PowerShellExecutor) }));
            Assert.That(catalog.PathStyle, Is.EqualTo(PathStyle.Local), "pwsh tells the style of its system");
            Assert.That(await catalog.ResolveCurrentPathAsync(), Is.EqualTo(path), "the shell follows the panel");
            Assert.That(catalog.Children.Select(entry => (entry.Name, entry.IsDirectory, entry.Size)), Is.EquivalentTo(
                new[]
                {
                    ("sub", true, 0L), ("notes with spaces.txt", false, 13L), ("Ünïcødé.txt", false, 8L)
                }));
            Assert.That(catalog.Children.Single(entry => entry.Name == "notes with spaces.txt").TimeStamp,
                Is.EqualTo(File.GetLastWriteTime(notes)).Within(TimeSpan.FromSeconds(1)));
            await Dispatcher.UIThread.InvokeAsync(() => LeftPanel.IsFocused = true);
            await UITest.WaitText("notes with spaces");

            // creating and deleting a directory from the panel
            await UITest.KeyInput(Key.F7);
            await UITest.StringInput("made");
            await UITest.KeyInput(Key.Enter);
            await UITest.WaitBuffer(_ => Directory.Exists(Path.Combine(directory, "made")) &&
                                         catalog.Children.Any(entry => entry.Name == "made"),
                "Directory is not created");
            await QuickSearchAndSelect("made");
            await UITest.KeyInput(Key.F8);
            await UITest.WaitText("delete made\\?");
            await UITest.KeyInput(Key.Enter);
            await UITest.WaitBuffer(_ => !Directory.Exists(Path.Combine(directory, "made")),
                "Directory is not deleted");

            await Task.Run(() =>
            {
                Assert.That(session.PrepareQuery(new CatShellMultiScript(path / "notes with spaces.txt"))
                    .Select(line => line.Line), Is.EqualTo(new[] { "first", "second" }));
                Assert.That(session.PrepareQuery(new GetLogicalDrivesShellMultiScript())
                    .Select(drive => drive.Target), Does.Contain(Path.GetPathRoot(directory)));

                session.ExecuteNonQuery(new CopyFileMultiScript(path / "notes with spaces.txt", path / "copy.txt"));
                session.ExecuteNonQuery(new MoveFileMultiScript(path / "copy.txt", path / "sub"));
                Assert.That(File.ReadAllText(Path.Combine(directory, "sub", "copy.txt")),
                    Is.EqualTo("first\nsecond\n"));
                session.ExecuteNonQuery(new CopyFileMultiScript(path / "sub", path / "sub copy"));
                Assert.That(File.ReadAllText(Path.Combine(directory, "sub copy", "copy.txt")),
                    Is.EqualTo("first\nsecond\n"), "a directory is copied with its content");
                session.ExecuteNonQuery(new TouchFileMultiScript(path / "empty"));
                session.ExecuteNonQuery(new MoveFileMultiScript(path / "empty", path / "sub copy" / "copy.txt"));
                Assert.That(new FileInfo(Path.Combine(directory, "sub copy", "copy.txt")).Length, Is.Zero,
                    "a moved file replaces the one of its name");
                session.ExecuteNonQuery(new TouchFileMultiScript(path / "touched"));
                using (var stream = new MemoryStream(binary))
                {
                    catalog.WriteStream(path / "binary.bin", stream);
                }

                using (Stream stream = catalog.ReadStream(path / "binary.bin"))
                using (var content = new MemoryStream())
                {
                    stream.CopyTo(content);
                    Assert.That(content.ToArray(), Is.EqualTo(binary));
                }

                Assert.That(Assert.Throws<UserErrorException>(() => session.ExecuteNonQuery(
                        new DeleteFileOrDirShellMultiScript(false, path / "missing")))!.Message,
                    Does.Contain("does not exist"));
                Assert.That(Assert.Throws<UserErrorException>(() => _ = session.PrepareQuery(
                        new ReadBase64ShellMultiScript(path / "missing")).ToArray())!.Message,
                    Does.StartWith("Could not find file"), "the failure of .NET is told as it is");
                Assert.That(Assert.Throws<UserErrorException>(() => _ = new PowerShellExecutor()
                        .PrepareScriptExecution(connection, "pwsh -NoProfile -Command 'exit 3'").ToArray())!.Message,
                    Does.EndWith("exited with code 3"));
                session.ExecuteNonQuery(new DeleteFileOrDirShellMultiScript(true, path / "sub"));
            });

            Assert.That(Directory.Exists(Path.Combine(directory, "sub")), Is.False);
            Assert.That(new FileInfo(Path.Combine(directory, "touched")).Length, Is.Zero);
            Assert.That(await File.ReadAllBytesAsync(Path.Combine(directory, "binary.bin")), Is.EqualTo(binary));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}