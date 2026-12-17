# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.3] - 2026-12-17

### Added
- The **Sound Emitter** Inspector shows what is wrong with the component above its fields, using `StudioInspector` from the core. Needs `com.studio.tools` 0.7.0.

## [0.1.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- In a narrow window the bus list moves above the selected-sound panel.

## [0.1.0] - 2026-12-17

### Added
- Runtime (`Studio.Runtime.Sound`, ships with the game): `SoundEvent` asset (several clips, random volume and pitch, loop, 2D/3D, distances, priority, cooldown, avoid-repeat, mixing bus), `StudioAudio` static entry point, `SoundEmitter` component and optional `StudioAudioSettings` asset.
- Pool of audio sources that grows up to a configurable limit and, when full, replaces the least important sound (priority, then volume, then age).
- Four mixing buses (Music, SFX, Ambience, UI) plus master, with volume and mute that apply to sounds already playing; optional AudioMixer group per bus; `SaveVolumes()` for options menus.
- Music with equal-power crossfade between tracks, fade in and fade out.
- Audio Manager window (`Studio/Audio/Audio Manager`): list with search and bus filter, audition (one play or five in a row) without entering Play Mode, inspector to edit the event, and a live mixer for Play Mode.
- "New from selected clips": groups variations (`footstep_01`, `footstep_02`) into one Sound Event next to the clips and guesses the bus from the folder name.
- Problems tab: events without clips, empty slots, long Music/Ambience clips that are not streamed, short SFX/UI clips set to Streaming and stereo SFX, with automatic fixes (Fix per row, Fix all with confirmation).
- Pre-build check (`SoundPreflightCheck`) for the Build Manager: events without clips stop the build, import problems warn. Requires core 0.3.0.
- Settings section in `Project Settings > Studio > Audio Manager` to create and edit the optional settings asset.
- Editor tests for the picker, ranges, volumes, voice replacement, crossfade, cooldown, the Sound Event asset, the validator, the fixer and the naming helpers.
