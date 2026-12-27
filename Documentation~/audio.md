[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# Audio

Sounds tuned in assets and played on a fixed number of voices, with crossfading music.

![An important sound takes the voice of the least important one](images/how-audio.gif)

| | |
|---|---|
| Assemblies | PocketKit.Audio, PocketKit.Audio.DI |
| Needs | VContainer for the glue |
| Source | Runtime/Audio |

## What it is for

Forty enemies shoot at once. With plain `AudioSource`s that is forty copies of the same shot, a wall of noise, and the victory
sound is lost in it. Here each sound says how important it is and how often it may play, and a fixed number of **voices** is
shared between all of them.

## How it works

1. A **SoundCue** asset holds the clips and everything you tune by ear. Code only says "play this cue".
2. A cue that was asked for too soon, or already has enough copies playing, is skipped.
3. If a voice is free, the sound takes it. If not, the least important sound gives way, or the new one is skipped if it is less
   important than all of them.
4. A cue with **Duck** turns the less important effects down while it plays.

## Step by step

**1. Make a cue.** `Create → Audio → Sound Cue`, then add one or more clips. With several, a different one plays each time.

| Field | Good first value |
|---|---|
| Priority | 10 for steps and coins, 50 for normal sounds, 90 for victory |
| Min Interval | 0.05 for sounds that come in crowds |
| Max Voices | 2 or 3 |
| Pitch Spread | 1, so repeats do not sound like a machine |
| Duck | 0.5 for the one or two sounds that must be heard |

**2. Start the player**

```csharp
// With VContainer (PocketKit.Audio.DI), in the app's scope, so music plays on across scenes:
builder.RegisterAudio(voices: 24);
builder.RegisterEntryPoint<SoundTicker>();

// Without it:
var sounds = new SoundPlayer(new UnitySoundOutput(), voices: 24);
```

**3. Tick it every frame.** Fades and limits run on this:

```csharp
public sealed class SoundTicker : ITickable
{
    private readonly SoundPlayer _sounds;

    public SoundTicker(SoundPlayer sounds) => _sounds = sounds;

    public void Tick() => _sounds.Tick(Time.unscaledDeltaTime);
}
```

**4. Play**

```csharp
_sounds.Play(_coinCue);

var engine = _sounds.Play(_engineCue);        // a cue with Loop on
_sounds.Stop(engine);                         // fades out

_sounds.Music.Play(_menuTrack);               // crossfades from the last track
_sounds.Music.SetLevel(0.4f);                 // quieter under a popup; 1 brings it back
```

**5. The settings screen**

```csharp
_sounds.SetVolume(SoundChannel.Music, 0.8f);
_sounds.SetVolume(SoundChannel.Effects, 0.5f);
_sounds.SetVolume(SoundChannel.Interface, 1f);
```

Volumes are not saved for you: keep them with the player's other settings and set them at the start.

## Common mistakes

| What you see | Why |
|---|---|
| No music, and loops are silent | Nothing calls `Tick`, so they never fade in. |
| Every sound plays only once or twice, then never again | The same: without `Tick`, finished sounds never free their voice. |
| Music stops after one round | The track's cue has **Loop** off. |
| Some sounds are missing in a crowd | **Min Interval**, **Max Voices** or a low **Priority** skipped them. That is their job; raise them if it is too much. |

## Details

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
