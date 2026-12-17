# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [0.1.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- In a narrow window each budget bar goes under its label, with the value after it.

## [0.1.0] - 2026-12-17

### Added
- Scene Auditor window (`Studio/Optimization/Scene Auditor`) that reads the open scene(s) in small slices, without blocking the editor and without modifying anything.
- Metrics against per-platform budgets, shown green, yellow or red: triangles, estimated draw calls, materials, texture memory, mesh memory, real-time lights and lights with real-time shadows. Only the first level of every LOD group is counted, and a mesh or texture shared by many objects is counted once.
- List of the most expensive objects, ordered by triangles, draw calls or memory; clicking a row selects the object in the scene.
- Suggestions: big objects without LODs, objects that could be marked Batching Static, mesh colliders that could be primitives, heavy non-convex mesh colliders and real-time shadows when the budget is tight. Each one can select the affected objects.
- Budgets for PC, Mobile and Console (editable, with any number of platforms), thresholds and the pre-build options in `Project Settings > Studio > Scene Auditor`, stored in `ProjectSettings/StudioSceneAuditor.asset`.
- Pre-build check (`SceneAuditorPreflightCheck`) for the Build Manager: audits the scenes open in the Editor against the default platform and warns, or stops the build when the settings say so. Requires core 0.3.0.
- Editor tests for the analysis, the suggestions, the formatting and the triangle counting.
