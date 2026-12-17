# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.1] - 2026-12-17

### Added
- The **Lighting Preset Controller** Inspector shows what is wrong with the component above its fields, using `StudioInspector` from the core. Needs `com.studio.tools` 0.7.0.

### Fixed
- Warning CS0618 for `LightingSettings.autoGenerate` in the bake runner: Unity marks it obsolete ("Auto Generate lighting is no longer supported") and names no replacement, so the check that stops a bake when it is on stays (older 6000.x editors can still have it on) with the warning silenced and the reason explained in a comment.

## [0.1.0] - 2026-12-17

### Added
- Lighting and Rendering window (`Studio/Lighting and Rendering/Lighting and Rendering`) with three tabs, built on the native `RenderSettings`, `Light` and `Lightmapping` APIs.
- Lighting presets: `LightingPreset` asset with skybox, ambient light (Skybox, Trilight, Flat), fog, reflection intensity, the main light (colour, intensity, direction, shadows) and an optional Volume Profile. Save the current scene as a preset, apply a preset to the scene (the sun light goes through Undo) and revert the last application (Unity does not expose the scene render settings to Undo).
- Runtime (included in builds): `LightingPresetController` switches or blends between presets by name or asset, with `PresetChanged`, UnityEvent-friendly `BlendToByName` and configurable blend time. Numbers and colours interpolate, the sun direction follows the shortest rotation, and values that cannot blend switch half way.
- Optional post-processing: `LightingVolumeBridge` assigns the preset's Volume Profile to a `Volume`; it exists only when `com.unity.render-pipelines.core` 14 or newer is installed. The preset stores the profile as a plain `ScriptableObject`, so the asset itself needs no render pipeline package.
- Background bake manager: bakes a queue of scenes one after another with `Lightmapping.BakeAsync`, saving each scene, without blocking the editor; progress, per-scene result, cancel, queue stored in `ProjectSettings/StudioRendering.asset`. Scenes without Lighting Settings or with Auto Generate on fail with a reason and the queue continues.
- Render validator: broken or missing shaders, Built-in shaders under URP, empty material slots, too many realtime lights or shadowed lights, static meshes without lightmap UVs, scenes with baked lights and no lighting data, and a missing skybox when the ambient light needs one; optionally empty Base Maps and every material of `Assets`. Scenes are read a few objects per editor tick. The rules are plain C# over a snapshot, with tests.
- Pre-build check for the Build Manager (errors block, warnings do not) and a settings page in **Project Settings > Studio**.
- Optional Debug Console commands `lighting`, `lighting-set` and `render-stats` (draw calls, SetPass calls and triangles through `ProfilerRecorder`).
- Editor tests for the state blending, the validator rules, the shader name rules and the bake queue.
- Documentation for the documentation viewer: README, validator rules page and the declared window screenshot (`Documentation~/screenshots.json`).
