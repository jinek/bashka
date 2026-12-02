# Bashka audio player plugin

Plays audio files with `F3`: `mp3`, `ogg`, `opus`, `m4a`, `mp4`, `aac`, `flac`, `wav`, `wma`, `ape`, `wv`, `ac3`, `mka`, `aiff` and more,, in local and remote shells and inside archives.
The player shows the title, artist, album, year, genre, format and embedded cover art,
live spectrum bars and the playback position. `Space` or `Enter` toggles play and pause,
`Escape` stops and closes the player.

Playback uses [SoundFlow](https://github.com/LSXPrime/SoundFlow) with its bundled miniaudio native library
and decodes through `SoundFlow.Codecs.FFMpeg`, so nothing has to be installed on the machine besides a working
audio output.

The FFmpeg libraries shipped with `SoundFlow.Codecs.FFMpeg` are licensed under the
[GNU LGPL v2.1 or later](https://www.gnu.org/licenses/old-licenses/lgpl-2.1.html) and are loaded as a separate
native library. FFmpeg is a trademark of Fabrice Bellard, originator of the FFmpeg project.

Install `Bashka.Plugins.AudioPlayer` from Bashka's **Plugins** catalog (`Alt+F1` or `Alt+F2`), then restart Bashka
to load it.

For development, run from `src`:

```sh
dotnet run --project Bashka.Plugins.AudioPlayer
```

This starts Bashka with the plugin registered. The project references the local
`Bashka.Plugins` APIs and uses `Bashka.Launcher` as a private development dependency.
