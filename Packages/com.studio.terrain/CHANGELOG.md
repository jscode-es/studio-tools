# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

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
