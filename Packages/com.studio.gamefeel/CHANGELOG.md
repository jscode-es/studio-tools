# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [0.1.0] - 2026-12-18

### Added
- `CameraShaker`: camera shake with the trauma model. It is applied only while the camera renders (the built-in pipeline callbacks and the `RenderPipelineManager` events), so no other script, Cinemachine included, ever sees it.
- `GameFeel.Shake`, `GameFeel.HitStop`, `GameFeel.SlowMotion` and `GameFeel.Play`: one call from code. The hit-stop is counted in real time, keeps the speed the game had, never un-pauses a paused game and lets go when something else changes `Time.timeScale`.
- `GameFeelPreset` (a shake and a hit-stop as an asset) and `GameFeelTrigger` (play it from a UnityEvent or when enabled).
- `ShakeMath` and `HitStopTimer`: plain logic with tests.
- Studio > Gameplay > Game Feel window: set up the camera, create example presets and try them in Play Mode. Inspector warnings for the shaker and the presets.
- Debug Console commands `shake` and `hitstop` (only with the Debug Console package).
