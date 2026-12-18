# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.3.0] - 2026-12-18

### Added
- **Non-destructive layers** (section 6 of the window). A `TerrainLayerStack` asset keeps the terrain's base heightmap (a `.base.bytes` file next to it, 16 bits per cell) and an ordered list of layers; applying the stack rebuilds the terrain from the base, so any layer can be edited, reordered, disabled or removed without losing work. Layer types: Noise (add, max or replace; optional round area), Hill, Plateau, Smooth, Road and River. Each layer has an opacity. One Undo step per apply, a progress bar with Cancel, and an optional live update (heightmaps up to 1025).
- **Rivers** (`RiverCarver`): a channel along a path whose bed never climbs, so it always flows in the direction it was drawn, with banks that blend into the ground. **Roads** reuse `PathCarver`.
- Roads and rivers take their path from the children of the selected object or, with the optional Splines package (`com.unity.splines` 2.0+), from its first spline (`TerrainPathSource`, `ITerrainPathReader`). Points are stored in terrain metres and can be dragged in the Scene view, as can the centre of areas.
- The stack remembers what it wrote: if the terrain was changed by hand since, Apply layers asks before discarding those changes (discard, cancel, or keep them as the new base). Restore base and Use terrain as base.
- `TerrainLayerEvaluator`, `TerrainHeightStorage` and `PathDistanceField` are plain C# with tests.

## [0.2.0] - 2026-12-17

### Added
- **Saved reliefs**: the noise settings of the Shape section can be saved by name, loaded and deleted. They are stored for each person in `UserSettings`, not in the project.
- **Water erosion** (`HydraulicErosion`): droplets roll downhill, pick up soil where they are fast and drop it where they slow down, cutting valleys and building fans of sediment. Droplets, seed, inertia and carrying capacity are configurable; the same seed gives the same result. Cancel leaves the terrain unchanged.
- **Vegetation**: a rules asset (`TerrainVegetationRules`) places trees and bushes on the terrain's own tree system by height and slope bands with soft edges, density per 1000 m2, clumps and clearings, a minimum distance and a random scale. Rules earlier in the list get their instances first, and an instance limit protects the frame rate. One Undo step; a Remove all trees button.
- `VegetationScatter`: the placement maths, plain C# with tests.

### Changed
- The window has a fifth section, Vegetation.

## [0.1.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.

## [0.1.0] - 2026-12-17

### Added
- Terrain Toolkit window (`Studio/World Building/Terrain Toolkit`) with four sections: create, shape, sculpt with rules and paint automatically. Editor only; nothing ships with the game.
- Create: terrains with a standard size (Small, Medium, Large or Custom) and a valid heightmap resolution, saved in `Assets/_Project/Terrain` and centred on the origin.
- Shape: seeded fractal noise with Plains, Hills and Mountains presets (feature size, octaves, persistence, lacunarity, ridges, power, height used and island edge), and heightmap import from a readable texture or a square 16-bit RAW file in either byte order.
- Sculpt: flatten and smooth a round zone around an object, smooth the whole terrain, thermal erosion with a stable slope angle, and a path carved along the children of an object through a Catmull-Rom curve with width, falloff and levelling.
- Paint: automatic layer painting by height and slope from a shareable `TerrainPaintRules` asset. The first rule is the base and later rules are painted over the earlier ones; edges can be broken up with noise. The weights of a point always add up to 1.
- Every change to the terrain is one Undo step; operations that replace the whole terrain ask for confirmation, and the long ones show a cancellable progress bar.
- Editor tests for the heightmap operations, the generator, the importers, the path curve and carving, the paint calculation, the paint rules, the size rules and the read and write on a real `TerrainData`.

### Notes
- The connection with the Prefab Painter (scattering vegetation and rocks with the same rules) is not included yet.
