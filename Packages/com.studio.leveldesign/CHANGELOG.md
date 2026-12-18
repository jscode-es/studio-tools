# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.5.0] - 2026-12-18

### Added
- **Dungeon Generator** (`Studio > Level Design > Dungeon Generator`): rooms joined by corridors, built from a seed and a `DungeonKit` of prefabs. A minimum spanning tree guarantees every room is reachable, extra corridors add loops, doors open where a corridor crosses a room, and walls close every open edge. The start room, the exit (the farthest room) and the enemy spawn points and props are placed as markers.
- `DungeonBuilder` component: builds in the editor (one Undo step, prefab links kept) and in a running game, with `Build On Start` and `Random Seed On Start`; `TryGetStartPosition`, `TryGetExitPosition` and a `Built` event; Scene view preview of rooms and corridors before generating.
- Create blockout kit: a ready-made grey `DungeonKit` made of Blockout pieces.
- `DungeonGenerator`, `DungeonLayout` and `DungeonSettings` are plain C# with tests; the Inspector warns about a missing or incomplete kit, rooms that do not fit and very heavy dungeons.
- **Decals** (`Studio > Level Design > Decals`, only with URP 14.0.0 or later): checks that the Decal Renderer Feature is on and enables it on every Universal Renderer that lacks it (one Undo step); warns about selected materials that cannot render as a decal; makes one prefab per decal material that the Prefab Painter paints flat on any surface (the projector sits under a root that the brush aligns to the normal, and inherits its scale); adds them to a palette with Align to Normal at 1; places a single decal in the Scene view lying on the surface under the centre.
- `DecalGeometry` (where a projector goes so its box reaches over bumps) and `DecalChecks` are plain C# with tests; the part that talks to URP lives in its own assembly, `Studio.Editor.Modules.LevelDesign.Decals`, which only compiles when the URP package is present.
- The tests assembly now references `Studio.Editor.Core`.

## [0.4.0] - 2026-12-17

### Added
- The Prefab Painter lists its Scene view controls in `Studio > Help > Shortcuts` (`IStudioShortcutSource`).
- Prefab Painter: **slope and height limits** in the palette (Min slope, Max slope, Limit by height, Lowest height, Highest height). The brush and the path placement leave out the spots where the ground is too flat, too steep, too low or too high. Along a path the slope only counts with Drop onto surface on, and the result says how many prefabs were left out.
- `PlacementMask`: the rule behind the limits, plain C# with tests.
- Prefab Painter: **Along a path**. Places the palette's prefabs at a fixed distance along a path, with side offset, random side shift, follow-the-path rotation, extra turn, drop onto surface and an optional closed loop. One Undo step.
- A path can be made of child objects (works everywhere) or a spline when the Splines package is installed (optional, enabled with a version define).
- **Create a path** button and `GameObject/Studio/Level Design/Create Path` menu item.
- Scene preview of the selected path and the spots where prefabs will go, while the window is open.
- Pure `PathSampler` and `PathPlacementMath` with tests.

## [0.2.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.2.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- Blockout Kit and Prefab Painter: pagers and messages wrap.

## [0.2.0] - 2026-12-17

### Added
- Prefab Painter (`Studio/Level Design/Prefab Painter`): paints or places prefabs on any surface.
- `PrefabPalette` asset (`Studio > Prefab Palette`): a shared list of weighted prefabs plus the brush rules that suit them (radius, density, minimum distance, uniform scale range, random turn, maximum tilt, alignment to the surface, vertical offset, grid snap) and the scene container for what is painted.
- Brush mode: scatters prefabs inside a disc that follows the mouse (Shift erases, Ctrl and the mouse wheel resize, Esc exits). Painting again over an area never crowds it. Place mode: one prefab per click with an outline that shows the exact rotation and scale it will get (R turns it 90 degrees). Every stroke is one Undo step.
- Prefabs land in a container per layer path (for example `Env/Rocks`), created on demand. Erasing only touches that container, and the brush ignores what is already painted.
- Palette window with thumbnails, search, paging (12 per page), per-prefab weight, use or leave out with a click, and adding prefabs or whole folders by drag and drop or from the Project selection.
- Editor tests for scattering, random rotation, scale and weighted choice, the palette, the search and the containers.
- Search and paging in the Blockout Kit window: 12 pieces per page, with a search box that matches name, group and shape (every word must match, case is ignored).
- The catalogue grows from 12 to 52 pieces in six groups: Structure, Openings, Circulation, Cover, Props and Volumes (wall variants, doors, windows, ramps, stairs, bridge, cover, crates, table, barrel, zones and triggers). Every preset passes the default player measures.
- A wider palette: 24 colours (greys, warm, green, cool and violet) plus the base grey as the first swatch. A palette saved by an earlier version is replaced once.
- A working colour: picking a colour recolours every thumbnail, is used by the pieces placed next and recolours the selected pieces. It is remembered per user and project (editor preferences), not in the shared settings.
- Thumbnails in the Blockout Kit window: every preset shows its shape drawn at an angle, shaded and in the colour of its role, with its size in metres. The thumbnails are drawn with UI Toolkit (`Painter2D`), so they need no render pipeline and follow the colours of the project settings.
- Drag and drop from the window into the scene view. While dragging, a ghost of the piece (translucent mesh, outline and label) shows where it will land, snapped to the grid. The piece stands on the surface under the mouse, or on the ground plane when there is none, and dropping creates it with Undo. A click still places it at the centre of the scene view.

### Changed
- Every piece now starts with the same base grey instead of one colour per role. The six role colours in the project settings are replaced by a single base colour and an opacity for zones and triggers (which stay see-through). Pieces without a colour of their own follow the base colour.
- Picking a swatch also recolours the selection (before, the palette only changed the selection).

### Fixed
- Compiler warnings: `BlockoutPiece` no longer hides `Object.DestroyObject`, and finding pieces uses the `FindObjectsByType` overload without a sort mode.

## [0.1.0] - 2026-12-17

### Added
- Blockout Kit (`Studio/Level Design/Blockout Kit`): a window to place, colour, swap and show or hide greybox pieces.
- `BlockoutPiece`: a component that generates its own mesh from a shape (box, ramp, stairs, cylinder, wall with a door or window) and a real size in metres. The pivot is the centre of the base. The mesh is rebuilt on enable and never saved with the scene.
- `Studio/Blockout Grid` shader (URP, hand-written HLSL): the grid is projected in world space on three axes, so it never stretches when a piece is resized and it lines up between neighbours. Minor and major lines, anti-aliased, with a fade at a distance. Main light, shadows, ambient light and fog.
- Colour per piece: each piece follows the colour of its role (floor, wall, cover, interactive, zone, trigger, generic) or keeps a colour of its own, picked freely or from a team palette. The colour is a per-renderer property, so no material is created per piece.
- See-through volumes for zones and triggers: blended material without depth writes or shadows, and a trigger box collider.
- Twelve presets sized for a human-scale character: floor, wall, wall with door, wall with window, column, ramp, stairs, platform, cover, crate, zone and trigger. They are placed at the centre of the scene view, snapped to the grid, under a `Blockout` root, with Undo.
- Player measures (height, radius, jump height, step height, maximum slope, minimum door and passage). The inspector warns about ramps that are too steep, steps that are too high or too shallow, and doors the player does not fit through. `BlockoutMetricsReference` draws the measures as gizmos in the scene view.
- Replace with final art: swaps a piece for a prefab keeping position and rotation, with three fit modes (keep size, fit uniformly, stretch) and optional alignment to the base. The piece stays in the scene, deactivated, and the swap can be reverted.
- Scene tools: select all pieces, show or hide the blockout in the scene view, update colours and materials, snap size to grid and bake the transform scale into the size.
- Project settings (`ProjectSettings/StudioBlockout.asset`) with a section in `Project Settings > Studio`: grid size, material folder, root name, role colours, palette and player measures.
- Editor tests for the mesh generation (volumes, winding, pivot, clamping), art fitting, the metrics check, the piece component, grid snapping and the presets.
