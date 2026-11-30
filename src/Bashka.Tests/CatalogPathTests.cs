using Bashka.Helpers;

namespace Bashka.Tests;

public class CatalogPathTests
{
    [TestCase("/home//me/", "/home/me", "/", new[] { "home", "me" })]
    [TestCase("/", "/", "/", new string[0])]
    [TestCase("./sub/./file", "sub/file", "", new[] { "sub", "file" })]
    [TestCase("", "", "", new string[0])]
    [TestCase(@"dir\name", @"dir\name", "", new[] { @"dir\name" })]
    public void PosixPathsAreNormalizedOnParse(string text, string written, string root, string[] segments)
    {
        CatalogPath path = CatalogPath.Parse(text, PathStyle.Posix);
        Assert.That(path.ToString(), Is.EqualTo(written));
        Assert.That(path.Root, Is.EqualTo(root));
        Assert.That(path.Segments, Is.EqualTo(segments));
    }

    [TestCase(@"C:\Users\Me", @"C:\Users\Me", @"C:\")]
    [TestCase("c:/users/me/", @"c:\users\me", @"c:\")]
    [TestCase("C:", @"C:\", @"C:\")]
    [TestCase(@"\\server\share\docs", @"\\server\share\docs", @"\\server\share\")]
    [TestCase(@"\Windows", @"\Windows", @"\")]
    public void WindowsPathsAreParsedOnAnySystem(string text, string written, string root)
    {
        CatalogPath path = CatalogPath.Parse(text, PathStyle.Windows);
        Assert.That(path.ToString(), Is.EqualTo(written));
        Assert.That(path.Root, Is.EqualTo(root));
    }

    [Test]
    public void EqualityFollowsTheStyle()
    {
        Assert.That(CatalogPath.Parse(@"C:\Users\Me", PathStyle.Windows),
            Is.EqualTo(CatalogPath.Parse("c:/users/me/", PathStyle.Windows)));
        Assert.That(CatalogPath.Parse("/Home", PathStyle.Posix),
            Is.Not.EqualTo(CatalogPath.Parse("/home", PathStyle.Posix)));
        Assert.That(CatalogPath.Parse("/home", PathStyle.Posix),
            Is.Not.EqualTo(CatalogPath.Parse("/home", PathStyle.Windows)));
        Assert.That(new HashSet<CatalogPath> { (CatalogPath)"/home/me/", (CatalogPath)"/home//me" },
            Has.Count.EqualTo(1));
        Assert.That((string)(CatalogPath)"/tmp/", Is.EqualTo("/tmp"));
    }

    [Test]
    public void NavigationOperations()
    {
        var home = (CatalogPath)"/home";
        Assert.That(home / "me", Is.EqualTo((CatalogPath)"/home/me"));
        Assert.That(home / "me/docs", Is.EqualTo((CatalogPath)"/home/me/docs"));
        Assert.That(home / "/etc", Is.EqualTo((CatalogPath)"/etc"));
        Assert.That(CatalogPath.Parse(@"C:\Users", PathStyle.Windows) / "Me/Docs",
            Is.EqualTo(CatalogPath.Parse(@"c:\users\me\docs", PathStyle.Windows)));
        Assert.That(CatalogPath.Empty / "docs", Is.EqualTo((CatalogPath)"docs"));
        Assert.That(home.Combine((CatalogPath)"me/docs"), Is.EqualTo((CatalogPath)"/home/me/docs"));
        Assert.That(home.Combine((CatalogPath)"/etc"), Is.EqualTo((CatalogPath)"/etc"));
        Assert.That(home.Combine(CatalogPath.Empty), Is.SameAs(home));
        Assert.That(CatalogPath.Empty.Combine(home), Is.SameAs(home));

        Assert.That(((CatalogPath)"/home/me").Parent, Is.EqualTo(home));
        Assert.That(home.Parent, Is.EqualTo((CatalogPath)"/"));
        Assert.That(((CatalogPath)"/").Parent, Is.Null);
        Assert.That(((CatalogPath)"roots").Parent, Is.EqualTo(CatalogPath.Empty));
        Assert.That(CatalogPath.Empty.Parent, Is.Null);
        Assert.That(((CatalogPath)"/").Name, Is.EqualTo("/"));

        Assert.That(((CatalogPath)"/home/me").StartsWith(home), Is.True);
        Assert.That(home.StartsWith(home), Is.True);
        Assert.That(((CatalogPath)"/homework").StartsWith(home), Is.False);
        Assert.That(((CatalogPath)"sub/file").StartsWith(CatalogPath.Empty), Is.True);
    }
}