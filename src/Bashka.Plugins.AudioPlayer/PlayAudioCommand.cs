using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.Dialog.Abstract;
using Bashka.Plugins.Core.FunctionKeys;
using Bashka.Plugins.Core.Worker.Schedulers;
using Bashka.Plugins.Foundation.FileSystem;
using SoundFlow.Abstracts;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Metadata;
using SoundFlow.Metadata.Models;
using SoundFlow.Providers;

namespace Bashka.Plugins.AudioPlayer;

public sealed class PlayAudioCommand(
    IDialogProvider dialogProvider,
    WorkerTaskFactory workerTaskFactory,
    Func<AudioEngine> engineFactory)
    : CatalogCommand<IReadStreamCatalog, FileEntry>(
        @"\.(wav|mp3|flac|ogg|oga|opus|m4a|m4b|mp4|aac|alac|wma|ape|wv|ac3|mka|aif|aiff|mp2|au|tta|dsf|mpc|tak|ra)$",
        false, true), IFunctionBarCatalogCommand
{
    public override async Task ExecuteAsync(CatalogCommandContext<IReadStreamCatalog, FileEntry> context)
    {
        FileEntry entry = context.SingleEntry;
        using AudioEngine engine = engineFactory();
        engine.RegisterCodecFactory(new FFmpegCodecFactory());

        StreamDataProvider provider = null!;
        SoundFormatInfo? info = null;
        // SoundFlow reads synchronously by waiting for its own async reading, which continues on the current
        // scheduler, so it must not be the busy UI or worker one: a network stream would wait forever
        await workerTaskFactory.StartNewWorkerTask((_, _, _) => Task.Run(() =>
        {
            Stream stream = ((IReadStreamCatalog)entry.ParentCatalog).ReadStream(entry.FullPath);
            try
            {
                if (!stream.CanSeek)
                    stream = new SeekableBufferedStream(stream, entry.Size);

                info = SoundMetadataReader.Read(stream,
                    new ReadOptions { ReadAlbumArt = true, DurationAccuracy = DurationAccuracy.FastEstimate }).Value;
                stream.Position = 0;
                // ReSharper disable once AccessToDisposedClosure really annoying
                provider = new StreamDataProvider(engine,
                    AudioPlayerDialogContent.SourceFormat(info?.ChannelCount, info?.SampleRate), stream);
            }
            catch
            {
                stream.Dispose();
                throw;
            }
        }, CancellationToken.None));

        using var content = new AudioPlayerDialogContent(entry.Name, provider, info, engine);
        await dialogProvider.ShowDialogAsync(content);
    }
}
