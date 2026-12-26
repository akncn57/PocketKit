[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Audio

Sounds tuned in assets and played on a fixed number of voices, with crossfading music.

| | |
|---|---|
| Assemblies | PocketKit.Audio, PocketKit.Audio.DI |
| Needs | VContainer for the glue |
| Source | Runtime/Audio |

## Use

Plays `SoundCue`s on a fixed number of voices, so a crowd of sounds never drowns the important ones.

```csharp
// In the app's LifetimeScope (PocketKit.Audio.DI), so music plays on across scenes:
builder.RegisterAudio(voices: 24);

_sounds.Play(_shotCue);
var loop = _sounds.Play(_engineCue);   // a cue with Loop on
_sounds.Stop(loop);                    // fades out
_sounds.Music.Play(_menuTrack);        // crossfades
_sounds.SetVolume(SoundChannel.Effects, 0.5f);
```

- **Tick it:** something must call `SoundPlayer.Tick(Time.unscaledDeltaTime)` every frame (e.g. an `ITickable`); fades
  and limits run on it. The scene needs an `AudioListener`.
- **`SoundCue`** (`Create → Audio → Sound Cue`) holds everything tuned by ear: clips, volume, random spread, smallest
  interval, copies at once, priority, ducking, loop fades and a pitch that climbs on quick repeats.
- **Busy voices:** the least important sound gives way. Cues with `Duck` turn less important effects down while they play.
- **Pause:** `SetLoopsPaused(true)` fades out the loops marked `Held With Game`; they go on from where they were.
- `SilentSoundPlayer` plays nothing: for tests and tools.

## Headphones and Bluetooth

When the audio device changes, Unity may stop every source. `UnitySoundOutput` listens for it and starts the music and the
loops again, from their beginning. One-shots are not repeated.
