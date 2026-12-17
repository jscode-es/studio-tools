# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.2] - 2026-12-17

### Added
- The **World Streamer** Inspector shows what is wrong with the component above its fields, using `StudioInspector` from the core. Needs `com.studio.tools` 0.7.0.

## [0.1.1] - 2026-12-17

### Added
- The pre-build check offers a repair in the Studio Health panel ("Enable cell scenes in the build"). Needs `com.studio.tools` 0.6.0.

## [0.1.0] - 2026-12-17

### Added
- `World Streamer`: streams a world split into a grid of square cells, each cell layer an additive scene, on the native `SceneManager`. A cell loads inside its layer's load radius and unloads outside its (larger) unload radius, so cells on the border do not flicker. Loads go nearest first, then towards the direction of travel (look ahead), with a limit of simultaneous loads that counts loads already in flight.
- Layers per cell with their own radii (terrain far, details near), chosen when splitting by the `Streaming Layer Tag` component.
- Optional floating origin: recentres the cell scenes, the listed objects and the focus when the focus gets far from the origin, in multiples of the cell size, and raises `WorldStreaming.OriginShifted`.
- `WorldStreaming` events (`CellLoaded`, `CellUnloading`, `CellUnloaded`, `OriginShifted`), blockers to pause streaming, and `WorldStreamer.InitialLoadCompleted`.
- The decisions are plain C# (`StreamingGrid`, `WorldLayout`, `StreamingPlanner`) with tests; `StreamingWorld` holds the cell size, origin, layers, cells and limits.
- World Streaming window (`Studio/World Building/World Streaming`): world setup, splitting a scene into cells (preview with objects that stick out of their cell and references that would break, never changes the source scene on disk), splitting a terrain into aligned tiles (heights, textures and layers), a cell map coloured by state with the scene size on disk and a way to open several cells together, and the validator.
- Scene view overlay that draws the cells around the view pivot, coloured by whether their scene is open.
- Validator: world structure (cell size, layers and radii, concurrent loads), cell scene files (missing, not in the Build Settings, shared by two cells, enormous) and, for open cells, empty scenes and objects crossing the border. The rules are plain C# over a snapshot, with tests.
- Pre-build check for the Build Manager (errors block, warnings do not) and a settings page in **Project Settings > Studio**.
- Optional integrations through small assemblies that only exist when the other package is installed: Scene Loader (`Streaming Scene Loader Bridge`: pauses while a group loads and keeps the loaded cells), Save System (`Cell State Store`: remembers the state of unloaded cells and restores it when they load again) and Debug Console (`cells`, `stream`).
- Editor tests for the grid, layout, planner, world data, scene split plan, terrain split plan and validator rules.
- Documentation for the documentation viewer: README, validator rules page and the declared window screenshot (`Documentation~/screenshots.json`).
