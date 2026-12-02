using System.Globalization;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Bashka.Plugins.Core.Dialog.Abstract;
using SoundFlow.Abstracts;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Metadata.Models;
using SoundFlow.Providers;
using SoundFlow.Structs;
using SoundFlow.Visualization;

namespace Bashka.Plugins.AudioPlayer;

public sealed class AudioPlayerDialogContent : DialogContent, IDisposable
{
    private const string BarLevels = " ▁▂▃▄▅▆▇█";
    private const int BarCount = 32;
    private const int FftSize = 1024;

    private readonly AudioPlaybackDevice _device;
    private readonly SoundPlayer _player;
    private readonly StreamDataProvider _provider;
    private readonly SpectrumAnalyzer _spectrum;
    private readonly DispatcherTimer _timer;

    /// <param name="provider">Owned and disposed by the player</param>
    public AudioPlayerDialogContent(string fileName, StreamDataProvider provider, SoundFormatInfo? info,
        AudioEngine engine)
        : base("Sound Preview", "centered", "min_size") //todo: introduce smart small size
    {
        SoundTags? tags = info?.Tags;
        SongTitle = string.IsNullOrWhiteSpace(tags?.Title) ? Path.GetFileNameWithoutExtension(fileName) : tags.Title;
        Artist = tags?.Artist ?? string.Empty;
        Album = string.Join(" · ", new[] { tags?.Album, tags?.Year?.ToString(CultureInfo.InvariantCulture) }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
        Genre = tags?.Genre ?? string.Empty;
        Details = info == null ? string.Empty : DescribeFormat(info);
        if (tags?.AlbumArt is { Length: > 0 } albumArt)
            Cover = new Bitmap(new MemoryStream(albumArt, false));

        // FFmpeg decodes to the channels and rate of the file whatever is asked, so the playback is built around
        // them and the device converts to the hardware
        _provider = provider;
        AudioFormat format = SourceFormat(_provider.FormatInfo?.ChannelCount, _provider.SampleRate);
        _device = engine.InitializePlaybackDevice(null, format);
        _player = new SoundPlayer(engine, format, _provider);
        _spectrum = new SpectrumAnalyzer(format, FftSize);
        _player.AddAnalyzer(_spectrum);
        _device.MasterMixer.AddComponent(_player);
        _device.Start();
        _player.Play();

        Duration = _player.Duration > 0 ? _player.Duration : info?.Duration.TotalSeconds ?? 0;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background,
            (_, _) => Refresh());
        Refresh();
    }

    public string SongTitle { get; }
    public string Artist { get; }
    public string Album { get; }
    public string Genre { get; }
    public string Details { get; }
    public Bitmap? Cover { get; }
    public double Duration { get; }
    public double Position { get; private set; }
    public bool IsPlaying { get; private set; }
    public string Spectrum { get; private set; } = string.Empty;

    public string TimeText
    {
        get
        {
            string format = Duration >= TimeSpan.SecondsPerHour ? @"h\:mm\:ss" : @"mm\:ss";
            return $"{FormatTime(Position, format)} / {FormatTime(Duration, format)}";
        }
    }

    public string PlayPauseText => IsPlaying ? "❚❚ Pause" : "► Play";

    public void Dispose()
    {
        _timer.Stop();
        _device.Stop();
        _device.MasterMixer.RemoveComponent(_player);
        _player.Dispose();
        _provider.Dispose();
        _device.Dispose();
        Cover?.Dispose();
    }

    public void TogglePlay()
    {
        if (_player.State == PlaybackState.Playing)
        {
            _player.Pause();
        }
        else
        {
            if (_player.State == PlaybackState.Stopped)
                _player.Seek(0f);
            _player.Play();
        }

        Refresh();
    }

    private void Refresh()
    {
        IsPlaying = _player.State == PlaybackState.Playing;
        Position = IsPlaying || _player.State == PlaybackState.Paused ? Math.Min(_player.Time, Duration) : Duration;
        Spectrum = IsPlaying ? RenderSpectrum(_spectrum.SpectrumData) : new string(BarLevels[1], BarCount);
    }

    private static string RenderSpectrum(IReadOnlyCollection<float> bins)
    {
        char[] bars = new char[BarCount];
        for (int bar = 0; bar < BarCount; bar++)
        {
            int from = (int)Math.Pow(bins.Count, (double)bar / BarCount);
            int to = Math.Max(from + 1, (int)Math.Pow(bins.Count, (double)(bar + 1) / BarCount));
            float peak = bins.Skip(from).Take(to - from).DefaultIfEmpty().Max();
            double decibels = 20 * Math.Log10(peak / (FftSize / 4d) + 1e-9);
            double level = Math.Clamp((decibels + 60) / 60, 0, 1);
            bars[bar] = BarLevels[1 + (int)Math.Round(level * (BarLevels.Length - 2))];
        }

        return new string(bars);
    }

    internal static AudioFormat SourceFormat(int? channels, int? sampleRate)
    {
        int channelCount = channels is > 0 ? channels.Value : 2;
        return new AudioFormat
        {
            Format = SampleFormat.F32,
            Channels = channelCount,
            Layout = AudioFormat.GetLayoutFromChannels(channelCount),
            SampleRate = sampleRate is > 0 ? sampleRate.Value : 48000
        };
    }

    private static string DescribeFormat(SoundFormatInfo info)
    {
        string?[] parts =
        [
            string.IsNullOrWhiteSpace(info.CodecName) ? info.FormatName : info.CodecName,
            info.Bitrate > 0 ? $"{info.Bitrate / 1000} kbps" : null,
            info.SampleRate > 0 ? $"{info.SampleRate / 1000d:0.#} kHz" : null,
            info.ChannelCount switch { 1 => "mono", 2 => "stereo", > 2 => $"{info.ChannelCount} ch", _ => null }
        ];
        return string.Join(" · ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    private static string FormatTime(double seconds, string format)
    {
        return TimeSpan.FromSeconds(seconds).ToString(format, CultureInfo.InvariantCulture);
    }
}
