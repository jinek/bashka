using System.Text.RegularExpressions;
using Autofac;
using Avalonia;
using Avalonia.Input;
using Avalonia.Threading;
using Bashka.Helpers;
using Bashka.Launcher;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.Configuration;
using Bashka.Plugins.Core.Orthodox;
using Bashka.Tests.Helpers;

namespace Bashka.Tests.E2E;

[TestFixture]
public class FavoritesTests : BashkaAppTestBase
{
    [TearDown]
    public void DeleteFavorites()
    {
        TestDataDirectory.DeleteSettings();
        if (Directory.Exists(RootsCatalog.UserFavoritesLocation))
            Directory.Delete(RootsCatalog.UserFavoritesLocation, true);
    }

    private static string Sandbox => Path.Combine(TestContext.CurrentContext.TestDirectory, "E2ESandbox");

    private static string First =>
        Path.Combine(TestContext.CurrentContext.TestDirectory, "CurrentRowSandbox", "first");

    private static OrthodoxCommander Commander => MainWindow.Scope.Resolve<OrthodoxCommander>();

    protected override AppBuilder CreateAppBuilder()
    {
        AppBuilder builder = base.CreateAppBuilder();
        Directory.CreateDirectory(Path.GetDirectoryName(Settings.StateFilePath)!);
        DeleteFavorites();
        Directory.CreateDirectory(RootsCatalog.UserFavoritesLocation);
        File.WriteAllText(Path.Combine(RootsCatalog.UserFavoritesLocation, "root.desktop"),
            "[Desktop Entry]\nType=Link\nName=Root\nURL=file:///\n");
        File.WriteAllText(Settings.StateFilePath,
            $"[OrthodoxCommander(state)]\nLeftPath = {First}\nRightPath = {Sandbox}\n");
        return builder;
    }

    [Test]
    public async Task FavoritesAreAddedMergedAndDeleted()
    {
        await UITest.WaitNoText("Processing");
        await UITest.WaitBuffer(_ => Commander.LeftPanel?.CurrentCatalog?.CurrentPath == (CatalogPath)First &&
                                     Commander.RightPanel?.CurrentCatalog?.CurrentPath == (CatalogPath)Sandbox,
            "Panels are not opened at the saved locations");

        // the first root is the location of another panel, merged with the same pre-saved one, named by full path
        await ShowLeftRoots();
        await UITest.WaitBuffer(_ => LeftRoots() is [{ Path: var path, Name: var name }, ..] &&
                                     path == (CatalogPath)Sandbox && name == Sandbox,
            "The first root is not the location of the right panel");
        Assert.That(LeftRoots().Count(entry => entry.Path == (CatalogPath)Sandbox), Is.EqualTo(1),
            "Location of another panel is not merged with the pre-saved one");
        Assert.That(LeftRoots().Single(entry => entry.Path == (CatalogPath)First).Name, Is.EqualTo(First));
        Assert.That(LeftRoots().Single(entry => entry.Path == (CatalogPath)"/").Name, Is.EqualTo("Root"),
            "Favorite is not merged with the drive of the file system catalog");
        Assert.That(LeftRoots().GroupBy(entry => (entry.ParentCatalog.TypeKey, entry.Path)),
            Has.All.Matches<IGrouping<(string, CatalogPath), Entry>>(group => group.Count() == 1),
            "Roots are duplicated");
        await HideRoots();

        // added favorite is merged with the pre-saved location of the left panel
        await UITest.KeyInput(Key.F3, RawInputModifiers.Alt);
        await UITest.WaitBuffer(_ => LeftRoots().Count(entry => entry.Path == (CatalogPath)First) == 1 &&
                                     LeftRoots().Where(entry => entry.Path == (CatalogPath)First)
                                         .OfType<FavoriteEntry>().Any(),
            "Added favorite is not shown once among roots");
        Assert.That(Directory.GetFiles(RootsCatalog.UserFavoritesLocation), Has.Length.EqualTo(2));

        // deleting from user favorites opened in the panel from everything
        await Dispatcher.UIThread.InvokeAsync(() =>
            Commander.LeftPanel!.SelectedRoot = LeftRoots().Single(entry => entry.Name == "everything"));
        await UITest.WaitText(@"║user favorites ");
        await QuickSearchAndOpen("user");
        await UITest.WaitBuffer(
            _ => Commander.LeftPanel!.CurrentCatalog?.CurrentPath == (CatalogPath)"everything/user favorites",
            "Favorites are not opened in the panel");
        await QuickSearchAndSelect("*first");
        await UITest.KeyInput(Key.F8);
        await UITest.WaitText($"Remove {Regex.Escape(First)} from favorites\\?");
        await UITest.KeyInput(Key.Enter);
        await UITest.WaitBuffer(
            _ => !LeftRoots().Where(entry => entry.Path == (CatalogPath)First).OfType<FavoriteEntry>().Any(),
            "Deleted favorite is still among roots");
        Assert.That(Directory.GetFiles(RootsCatalog.UserFavoritesLocation), Has.Length.EqualTo(1));
        Assert.That(LeftRoots().Count(entry => entry.Path == (CatalogPath)First), Is.EqualTo(1),
            "Pre-saved location is kept after the favorite is deleted");

        // a location follows its panel, the rest of roots is not reloaded
        Entry everything = LeftRoots().Single(entry => entry.Name == "everything");
        await Dispatcher.UIThread.InvokeAsync(() => Commander.RightPanel!.CurrentCatalog!.NavigateBack());
        await UITest.WaitBuffer(_ => LeftRoots() is [{ Path: var path }, ..] && path != (CatalogPath)Sandbox &&
                                     path == Commander.RightPanel!.CurrentCatalog!.CurrentPath,
            "The first root does not follow the location of the right panel");
        Assert.That(LeftRoots(), Has.Some.SameAs(everything), "Roots are reloaded");

        // the chosen root is not entered again when roots follow the panels
        await Dispatcher.UIThread.InvokeAsync(() =>
            Commander.LeftPanel!.SelectedRoot = LeftRoots().Single(entry => entry.Name == "Root"));
        await UITest.WaitBuffer(_ => Commander.LeftPanel!.CurrentCatalog?.CurrentPath == (CatalogPath)"/",
            "Root is not entered");
        await Dispatcher.UIThread.InvokeAsync(() =>
            Commander.LeftPanel!.CurrentCatalog!.NavigateAsync((CatalogPath)"tmp"));
        await Dispatcher.UIThread.InvokeAsync(() => Commander.RightPanel!.CurrentCatalog!.NavigateBack());
        await UITest.WaitBuffer(_ => LeftRoots() is [{ Path: var right }, ..] &&
                                     right == Commander.RightPanel!.CurrentCatalog!.CurrentPath,
            "The first root does not follow the location of the right panel");
        await UITest.WaitNoText("Processing");
        Assert.That(Commander.LeftPanel!.CurrentCatalog!.CurrentPath, Is.EqualTo((CatalogPath)"/tmp"),
            "The chosen root is entered again");
        Assert.That(
            Commander.RightPanel!.Roots.ToArray() is [{ Path: var first }, FavoriteEntry { Name: "Root" }, ..] &&
            first == (CatalogPath)"/tmp",
            Is.True,
            "A panel is listed not only by its current location");
    }

    private static Entry[] LeftRoots()
    {
        return [.. Commander.LeftPanel?.Roots ?? []];
    }
}