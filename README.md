# Editor System Volume

A small Editor-only toolbar overlay for the Unity Scene View that lets you control the
**operating system audio volume** directly from the editor — without reaching for the OS
mixer. The slider sets the volume for the Unity Editor process on Windows and Linux, and
the system-wide output volume on macOS. The value persists across Editor sessions via
`EditorPrefs` and is restored on startup.

![Preview](Docs/preview.png)

## How it works

The overlay is a `ToolbarOverlay` registered on the Scene View (`EditorSystemVolumeOverlay`),
containing a single `EditorSystemVolumeElement` — a compact button showing the current
volume (e.g. `0.85`) that expands into a `Slider(0, 1)` on click.

Volume changes are dispatched through `PlatformAudioVolume` to a platform-specific
implementation:

| Platform | Implementation | Scope | Mechanism |
|---|---|---|---|
| **Windows** | `WindowsAudioVolume` | Per-process (Unity Editor only) | COM `IMMDeviceEnumerator` → `IAudioSessionManager2` → finds the session matching the current PID → `ISimpleAudioVolume.SetMasterVolume` |
| **macOS** | `MacOSAudioVolume` | System-wide (all apps) | `osascript -e "set volume output volume N"` |
| **Linux** | `LinuxAudioVolume` | Per-process (Unity Editor only) | `pactl list sink-inputs` → finds the sink-input matching the current PID → `pactl set-sink-input-volume N P%` |

On Editor launch, `EditorSystemVolumeRestorer` (decorated with `[InitializeOnLoad]`) reads
the saved volume from `EditorPrefs` and applies it once via `EditorApplication.update`.

## Install

**Option A — Git URL (recommended):** In Unity, open `Window > Package Manager > + > Add package from git URL…` and paste the repository URL.

**Option B — Local folder:** Clone/download this repo, then in Package Manager choose `Add package from disk…` and select the `package.json` file.

The package is Editor-only (`EditorSystemVolume.asmdef` limits the assembly to the Editor
platform) and has no external dependencies.

## Settings

All state lives in `EditorPrefs` (per-machine, not per-project).

| Key | Default | Meaning |
|---|---|---|
| `EditorSystemVolume_Volume` | `1.0` | Current volume level, `0.0`–`1.0`. |
| `EditorSystemVolume_Expanded` | `false` | Whether the slider is expanded in the overlay. |

## Platform notes

- **Windows** — per-process volume. Only the Unity Editor's audio session is affected; other
  applications keep their own volume. Uses COM interop directly from C# (no native DLL).

- **macOS** — system-wide volume. No public per-process audio API exists on macOS, so the
  overlay falls back to `osascript`, which changes the master output volume for all
  applications. This is a known limitation.

- **Linux** — per-process volume via `pactl` (PulseAudio or PipeWire with `pipewire-pulse`
  running). Requires `pactl` to be installed and a PulseAudio-compatible daemon to be
  active. The `pactl list sink-inputs` output is parsed to find the sink-input belonging to
  the current process; the parsing is format-dependent and may break across `pactl` versions
  or system locales.

## Limitations

- **macOS affects all audio.** There is no supported per-process volume API on macOS; the
  overlay changes the system-wide output volume.

- **Linux requires PulseAudio/PipeWire.** If `pactl` is missing or no PulseAudio-compatible
  daemon is running, `SetVolume` returns `false` and the slider has no effect.

- **Linux `pactl` parsing is fragile.** The `list sink-inputs` text format is not a stable
  API and can vary between versions or locales. If the sink-input for the Editor process
  isn't found, the volume won't change.

- **Windows COM session lookup requires an active audio session.** If the Editor hasn't
  produced any audio yet (no clip played), there may be no session to find and the volume
  won't apply until audio starts.

- **No mute toggle.** The slider goes down to `0.0` (effectively muted) but there is no
  dedicated mute button.

## License

MIT — see [LICENSE](LICENSE).
