# Editor System Volume — Feature Index

> Scene View toolbar overlay that controls the operating system audio volume from inside the Unity Editor. Editor-only; no runtime footprint. Current version: **1.0.0**.

---

## Layer Map

```
EditorSystemVolumeOverlay (ToolbarOverlay, Scene View)
└── EditorSystemVolumeElement (VisualElement)
    ├── Button (volume value, click to expand/collapse slider)
    └── Slider (0..1, hidden until expanded)
        └── PlatformAudioVolume.SetVolume  — dispatches to platform impl
            ├── WindowsAudioVolume   — COM IAudioSessionManager2, per-process
            ├── MacOSAudioVolume     — osascript, system-wide
            └── LinuxAudioVolume     — pactl, per-process

EditorSystemVolumeRestorer ([InitializeOnLoad])
└── EditorApplication.update → reads EditorPrefs, applies once on startup
```

This tool is pure editor tooling (not a runtime gameplay feature), so the project's Back+View pattern does not apply — `EditorSystemVolumeOverlay` plays the orchestrator role instead.

---

## Classes

| Class | File | Role | Key API |
|-------|------|------|---------|
| `EditorSystemVolumeRestorer` | [EditorSystemVolumeOverlay.cs](EditorSystemVolumeOverlay.cs) | `[InitializeOnLoad]` static ctor; restores saved volume from `EditorPrefs` on Editor launch via `EditorApplication.update` (self-unsubscribes after first successful apply) | — |
| `EditorSystemVolumeOverlay` | [EditorSystemVolumeOverlay.cs](EditorSystemVolumeOverlay.cs) | `ToolbarOverlay` registered on `SceneView`, docked top toolbar by default; contains one element (`EditorSystemVolumeElement.Id`) | ctor `: base(Id)` |
| `EditorSystemVolumeElement` | [EditorSystemVolumeOverlay.cs](EditorSystemVolumeOverlay.cs) | `VisualElement`: button showing current volume (`F2`) + collapsible `Slider(0,1)`; writes to `EditorPrefs` on change, dispatches through `PlatformAudioVolume` | `Id` (const) |
| `PlatformAudioVolume` | [PlatformAudioVolume.cs](PlatformAudioVolume.cs) | Static dispatcher: routes `SetVolume` to the active platform impl via `UNITY_EDITOR_WIN` / `_OSX` / `_LINUX` defines; returns `false` on unsupported platforms | `SetVolume(float)` |
| `WindowsAudioVolume` | [WindowsAudioVolume.cs](WindowsAudioVolume.cs) | Windows per-process volume via COM: `CoCreateInstance(MMDeviceEnumerator)` → `GetDefaultAudioEndpoint` → `Activate(IAudioSessionManager2)` → `GetSessionEnumerator` → iterate sessions, match `GetProcessId` to current PID → `ISimpleAudioVolume.SetMasterVolume` | `SetVolume(float)` |
| `MacOSAudioVolume` | [MacOSAudioVolume.cs](MacOSAudioVolume.cs) | macOS system-wide volume via `osascript -e "set volume output volume N"` (0–100); no per-process API exists | `SetVolume(float)` |
| `LinuxAudioVolume` | [LinuxAudioVolume.cs](LinuxAudioVolume.cs) | Linux per-process volume via `pactl`: `list sink-inputs` → parse for `application.process.id` matching current PID → `set-sink-input-volume N P%` | `SetVolume(float)` |

---

## Persistence

| Key | Store | Default | Scope |
|-----|-------|---------|-------|
| `EditorSystemVolume_Volume` | `EditorPrefs` | `1.0` | Per-machine |
| `EditorSystemVolume_Expanded` | `EditorPrefs` | `false` | Per-machine |

Restoration on startup is handled by `EditorSystemVolumeRestorer`, which hooks `EditorApplication.update` in its static constructor and self-unsubscribes after the first successful `PlatformAudioVolume.SetVolume` call (some platforms return `false` if no audio session exists yet — in that case it keeps retrying on the next update tick).
