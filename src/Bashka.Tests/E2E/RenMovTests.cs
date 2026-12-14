//DUPFINDER_ignore

using Autofac;
using Avalonia.Input;
using Avalonia.Threading;
using Bashka.Helpers;
using Bashka.Launcher;
using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Orthodox;
using Bashka.Tests.Helpers;

namespace Bashka.Tests.E2E;

[TestFixture]
public class RenMovTests : BashkaAppTestBase
{
    [Test]
    public async Task RenameCursorAndMoveMarkedEntriesToOtherPanel()
    {
        DirectoryInfo sandbox = Directory.CreateTempSubdirectory("Bashka.RenMov.");
        try
        {
            string left = sandbox.CreateSubdirectory("left").FullName;
            string right = sandbox.CreateSubdirectory("right").FullName;
            await File.WriteAllTextAsync(Path.Combine(left, "first.txt"), "first");
            await File.WriteAllTextAsync(Path.Combine(left, "second.txt"), "second");
            Directory.CreateDirectory(Path.Combine(left, "folder"));
            await File.WriteAllTextAsync(Path.Combine(left, "folder", "child"), "child");

            await UITest.WaitNoText("Processing");
            IPanel rightPanel = MainWindow.Scope.Resolve<OrthodoxCommander>().RightPanel!;
            await Dispatcher.UIThread.InvokeAsync(() => LeftPanel.CurrentCatalog!.NavigateAsync((CatalogPath)left));
            await Dispatcher.UIThread.InvokeAsync(() => rightPanel.CurrentCatalog!.NavigateAsync((CatalogPath)right));
            await UITest.WaitText("RenMov");

            await QuickSearchAndSelect("folder");
            await UITest.KeyInput(Key.Insert);
            await QuickSearchAndSelect("first.txt");
            await UITest.KeyInput(Key.Insert);
            await QuickSearchAndSelect("second.txt");
            await UITest.KeyInput(Key.F6, RawInputModifiers.Shift);
            await UITest.WaitText("Rename or move second.txt to");
            await ReplaceInput("renamed file.txt");
            await UITest.WaitBuffer(_ => LeftPanel.SelectedEntry?.Name == "renamed file.txt",
                "Cursor did not follow the renamed file");
            Assert.That(LeftPanel.MarkedEntries.Select(entry => entry.Name),
                Is.EquivalentTo(new[] { "folder", "first.txt" }));

            await UITest.KeyInput(Key.F6);
            await UITest.WaitText("Rename or move 2 items to");
            await UITest.KeyInput(Key.Escape);
            await UITest.WaitNoText("Rename or move 2 items to");
            Assert.That(Directory.EnumerateFileSystemEntries(right), Is.Empty);

            string blocker = Path.Combine(sandbox.FullName, "blocker");
            await File.WriteAllTextAsync(blocker, "blocker");
            await UITest.KeyInput(Key.F6);
            await UITest.WaitText("Rename or move 2 items to");
            await ReplaceInput("../blocker/");
            await UITest.WaitText("File exists");
            await UITest.KeyInput(Key.Escape);
            Assert.That(File.ReadAllText(blocker), Is.EqualTo("blocker"));
            Assert.That(File.ReadAllText(Path.Combine(left, "first.txt")), Is.EqualTo("first"));
            Assert.That(Directory.Exists(Path.Combine(left, "folder")));

            await UITest.KeyInput(Key.F6);
            await UITest.WaitText("Rename or move 2 items to");
            await UITest.KeyInput(Key.Enter);
            await UITest.WaitBuffer(
                _ => rightPanel.CurrentCatalog!.Children.Count() == 2 && LeftPanel.MarkedEntries.Count == 0,
                "Moved entries did not appear in the other panel");
            Assert.That(File.ReadAllText(Path.Combine(right, "folder", "child")), Is.EqualTo("child"));
            Assert.That(File.ReadAllText(Path.Combine(right, "first.txt")), Is.EqualTo("first"));
            Assert.That(Directory.GetFileSystemEntries(left),
                Is.EqualTo(new[] { Path.Combine(left, "renamed file.txt") }));

            await QuickSearchAndSelect("renamed file.txt");
            await UITest.KeyInput(Key.F6);
            await UITest.WaitText("Rename or move renamed file.txt to");
            await ReplaceInput("renamed file.txt");
            await UITest.WaitText("are the same file");
            await UITest.KeyInput(Key.Escape);
            await UITest.KeyInput(Key.F6);
            await UITest.WaitText("Rename or move renamed file.txt to");
            await ReplaceInput(Path.Combine(right, "other's file.txt"));
            await UITest.WaitBuffer(_ => rightPanel.SelectedEntry?.Name == "other's file.txt",
                "Destination panel did not select the moved file");
            Assert.That(File.ReadAllText(Path.Combine(right, "other's file.txt")), Is.EqualTo("second"));
            Assert.That(Directory.EnumerateFileSystemEntries(left), Is.Empty);

            await Dispatcher.UIThread.InvokeAsync(() =>
                LeftPanel.SelectedRoot = LeftPanel.Roots.Single(entry => entry.Name == "everything"));
            await UITest.WaitBuffer(_ =>
                    LeftPanel.CurrentCatalog?.Children.Any(entry => entry.Name == "File system") == true &&
                    LeftPanel.IsFocused,
                "Left panel did not open the catalog list");
            await UITest.KeyInput(Key.Tab);
            await UITest.KeyInput(Key.F6);
            await UITest.WaitText("Rename or move other's file.txt to");
            await ReplaceInput("archive/");
            await UITest.WaitText("║archive ");
            Assert.That(File.ReadAllText(Path.Combine(right, "archive", "other's file.txt")), Is.EqualTo("second"));
        }
        finally
        {
            sandbox.Delete(true);
        }
    }

    [Test]
    public async Task PanelsShowWhatIsMovedBeforeAnError()
    {
        DirectoryInfo sandbox = Directory.CreateTempSubdirectory("Bashka.RenMov.");
        try
        {
            string left = sandbox.CreateSubdirectory("left").FullName;
            string right = sandbox.CreateSubdirectory("right").FullName;
            Directory.CreateDirectory(Path.Combine(left, "folder"));
            await File.WriteAllTextAsync(Path.Combine(left, "first.txt"), "first");
            Directory.CreateDirectory(Path.Combine(right, "first.txt"));

            await UITest.WaitNoText("Processing");
            IPanel rightPanel = MainWindow.Scope.Resolve<OrthodoxCommander>().RightPanel!;
            await Dispatcher.UIThread.InvokeAsync(() => LeftPanel.CurrentCatalog!.NavigateAsync((CatalogPath)left));
            await Dispatcher.UIThread.InvokeAsync(() => rightPanel.CurrentCatalog!.NavigateAsync((CatalogPath)right));
            await UITest.WaitText("RenMov");

            await QuickSearchAndSelect("folder");
            await UITest.KeyInput(Key.Insert);
            await QuickSearchAndSelect("first.txt");
            await UITest.KeyInput(Key.Insert);
            await UITest.KeyInput(Key.F6);
            await UITest.WaitText("Rename or move 2 items to");
            await UITest.KeyInput(Key.Enter);
            await UITest.WaitText("cannot overwrite directory");
            await UITest.KeyInput(Key.Escape);

            Assert.That(Directory.Exists(Path.Combine(right, "folder")));
            await UITest.WaitBuffer(_ => rightPanel.CurrentCatalog!.Children.Any(entry => entry.Name == "folder"),
                "The other panel does not show what is moved before the error");
            Assert.That(LeftPanel.MarkedEntries.Select(entry => entry.Name), Is.EqualTo(new[] { "first.txt" }));
        }
        finally
        {
            sandbox.Delete(true);
        }
    }

    private async Task ReplaceInput(string path)
    {
        await UITest.KeyInput(Key.A, RawInputModifiers.Control);
        await UITest.StringInput(path);
        await UITest.KeyInput(Key.Enter);
    }
}