using Avalonia.Media;
using Avalonia.Styling;
using Bashka.Plugins.Core.Abstract;
using Consolonia.Controls.Brushes;
using Consolonia.Controls.DataGrid;
using Consolonia.Core.Infrastructure;
using Consolonia.Modal;

namespace Bashka.Plugins.Core;

public class CoreVisualExtension : VisualExtension
{
    /// <remarks>
    ///     Created after the platform added its handlers, so the answer below is the last one
    /// </remarks>
    public CoreVisualExtension()
    {
        ConsoloniaPlatform.NotSupported += AnswerUnresolvedLineBrush;
    }

    protected override IEnumerable<string> StyleUris =>
    [
        "avares://Bashka.Plugins.Core/Worker/ProgressUI/ProgressDialogStyle.axaml"
    ];

    protected override IEnumerable<string> ResourceUris =>
    [
        "avares://Bashka.Plugins.Core/Orthodox/UI/Panel.axaml",
        "avares://Bashka.Plugins.Core/Orthodox/UI/VolkovCommander.axaml",
        "avares://Bashka.Plugins.Core/Dialog/Basic/OkCancelDialogContentBase.axaml",
        "avares://Bashka.Plugins.Core/Dialog/Basic/StringInputDialog.axaml",
        "avares://Bashka.Plugins.Core/Dialog/Basic/ApplicationErrorDialogContent.axaml",
        "avares://Bashka.Plugins.Core/Worker/ProgressUI/ProgressDialog.axaml"
    ];

    /// <summary>
    ///     A panel removed from the window (e.g. by switching the connection) loses the dynamic resource of its border
    ///     line brush while the render thread can still be drawing it, and Consolonia answers that request with a wrong
    ///     type crashing the render loop
    /// </summary>
    private static void AnswerUnresolvedLineBrush(NotSupportedRequest request)
    {
        if (request.ErrorCode == NotSupportedRequestCode.ExtractColorFromPenNotSupported &&
            request.Information.OfType<IPen>().Any(pen => pen.Brush is LineBrush { Brush: null }))
            request.SetHandled(Brushes.Transparent);
    }

    public override IEnumerable<IStyle> GetStyles()
    {
        return [new ModalTheme(), new AutoDataGridStyles(), .. base.GetStyles()];
    }
}