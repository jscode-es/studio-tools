# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.2.0] - 2026-12-17

### Added
- Workspace (`Studio/Project/Workspace`): open any scene of the project in one click (with the recent ones first, the Build Settings index and a filter), keep favorite assets at hand and set how the Hierarchy is drawn.
- Hierarchy marks: objects named like a header (`--- Environment ---`, `=== UI ===`) are drawn as section headers, and rules (name prefix or contains, tag, layer, component) tint a row and add a built-in icon. Rules are shared through `ProjectSettings/StudioWorkspace.asset` and edited in the window or in `Project Settings > Studio > Workspace`. Four default rules: cameras, lights, audio sources and canvases.
- `GameObject > Studio > Hierarchy Separator` creates a header object with the `EditorOnly` tag, so it is left out of builds.
- `Assets > Studio > Toggle Favorite` and drag and drop add or remove favorite assets. Favorites and recent scenes are personal (`UserSettings/`, not versioned).
- Scenes and favorites show up in the Studio search (requires core 0.6.0).
- Editor tests for separators, rules, lists and the scene filter.

## [0.1.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- Summary rows and action buttons wrap.

## [0.1.0] - 2026-12-17

### Added
- Project Setup window (`Studio/Project/Project Setup`) with a single "Set up project" action that creates the missing folders of the studio's standard structure without touching existing content and cleans up the Unity template. Status summary and collapsible details.
- Template cleanup: removes the Unity URP template tutorial (to the Trash) and moves its scenes, settings and input actions into `Assets/_Project`, listing the changes and asking for confirmation first.
- Optional `StudioProjectStructureAsset` to override the standard structure per project.
- Editor tests for the structure definition, the analysis, the folder creation and the template cleanup.
