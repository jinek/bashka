using Avalonia.Media;
using Avalonia.Threading;
using Bashka.Tests.Helpers;
using Consolonia.Controls.Brushes;

namespace Bashka.Tests.E2E;

[TestFixture]
public class LineBrushWorkaroundTests : BashkaAppTestBase
{
    [Test]
    public async Task LineBrushIsStillGivenToTheRenderThreadAsItIs()
    {
        await UITest.WaitNoText("Processing");
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            var lineBrush = new LineBrush();
            Assert.That(lineBrush.ToImmutable(), Is.SameAs(lineBrush),
                "Consolonia's LineBrush now gives the render thread an immutable copy. " +
                "Remove the AnswerUnresolvedLineBrush workaround from CoreVisualExtension and this reminder test.");
        });
    }
}