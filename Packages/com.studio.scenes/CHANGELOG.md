# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.4] - 2026-12-18

### Changed
- The Debug Console command `load` is now `loadscene` (`loadscene <idOrScene> [reload]`): the Save System also had a `load` (load a slot) and the console warned about the duplicate name.

## [0.1.3] - 2026-12-17

### Added
- The **Scene Load Trigger** Inspector shows what is wrong with the component above its fields, using `StudioInspector` from the core. Needs `com.studio.tools` 0.7.0.

## [0.1.2] - 2026-12-17

### Added
- The pre-build check offers a repair in the Studio Health panel ("Sync Build Settings": adds and enables the scenes the groups need, puts the Bootstrap scene first, never removes). Needs `com.studio.tools` 0.6.0.

## [0.1.1] - 2026-12-17

### Added
- `StudioScenes.KeepLoaded` and `StudioScenes.ReleaseKept`, so scenes that other modules load by themselves (World Streaming cells) survive a group change.

## [0.1.0] - 2026-12-17

### Added
- `StudioScenes`, the one entry point for loading scenes, on the native `SceneManager`: asynchronous loading, one load at a time, with `LoadStarted`, `ProgressChanged`, `LoadCompleted` and `LoadFailed` events. A load refuses to start when a scene is not in the Build Settings.
- Scene groups: `SceneGroup` assets with a main scene (which becomes the active scene) and additive scenes, loaded and unloaded together. The load plan (what to load, reload and unload) is plain C# with tests; scenes that are already loaded and still needed are kept, and the Bootstrap and persistent scenes are never unloaded.
- Transitions: a dependency-free fade with a progress bar (`ISceneTransition`), and an optional `UIKitLoadingScreen` for a screen made from the UI Kit "Loading" template (only exists when `com.studio.uikit` is installed). Progress is normalized so the bar reaches 100 % although Unity stops at 0.9.
- Bootstrap scene: the `Scene Bootstrap` component loads the first group at start and, in the editor, the scene Play was pressed from. Play starts the Bootstrap scene through `EditorSceneManager.playModeStartScene` (can be turned off).
- `Scene Load Trigger` component to load scenes from a UnityEvent without code.
- Scenes window (`Studio/Project/Scenes`): scene list with search and build state, groups (create from the open scenes, open a whole group), Build Settings sync with preview and confirmation (adds and enables what the groups need and puts the Bootstrap scene first; never removes), validator and setup (create the settings and a Bootstrap scene).
- Validator: groups without a main scene, scenes missing from the project or from the Build Settings, duplicate or untypeable group ids, repeated scenes, dead Build Settings entries, a Bootstrap scene that is not first, and optionally scenes no group uses. The rules are plain C# over a snapshot, with tests.
- Pre-build check for the Build Manager (errors block, warnings do not) and a settings page in **Project Settings > Studio**.
- Optional Debug Console commands `scene` and `load`.
- Editor tests for the load plan, the progress maths, the Build Settings plan, the validator rules and the group and settings data.
- Documentation for the documentation viewer: README, validator rules page and the declared window screenshot (`Documentation~/screenshots.json`).
