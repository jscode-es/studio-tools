# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.2.0] - 2026-12-18

### Added
- Studio commands `console.list` and `console.run`: list and run Debug Console commands in the game that is running, from the Commands window, the Unity command line or an AI agent. Needs core 0.8.0 (`minCoreVersion` in the catalog).

## [0.1.2] - 2026-12-17

### Fixed
- Command discovery lists loaded assemblies with `CurrentAssemblies.GetLoadedAssemblies()` on Unity 6.4 and newer (warning UAC005 for `AppDomain.GetAssemblies`); older versions keep the AppDomain fallback.
- The console host checks for an existing console with `FindAnyObjectByType` (warning CS0618 for `FindFirstObjectByType`).
- The console code is now compiled with `#if UNITY_EDITOR || DEBUG` instead of `DEVELOPMENT_BUILD`, which Unity deprecated (warning UAC0009). The behaviour is the same: editor and development builds only.

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- Long command usages wrap.

## [0.1.0] - 2026-12-17

### Added
- Debug Console: an in-game console (IMGUI, independent of the Input System and the render pipeline) opened with a key, with log capture from every thread, filters by level and text, FPS, frame time and memory.
- Commands: mark a static method with `[StudioCommand]` (string, bool, int, long, float, double and enum parameters, optional parameters, quoted arguments). Command history with Up and Down, Tab completion, `help` and `clear`.
- Built-in commands: `timescale`, `targetfps`, `gc` and `sysinfo`.
- Editor window (`Studio/QA and Debug/Debug Console`) with the console status, the settings and the commands found in the project.
- Settings asset (`Assets > Create > Studio > Debug Console Settings`, loaded from a `Resources` folder) and a section in `Project Settings > Studio`. The console works with defaults when there is no asset.
- All console code sits inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, so release builds contain no console; the attribute and the settings class live in small assemblies that are always compiled.
- Editor tests for the tokenizer, value conversion, command discovery, invocation, the console service, the log buffer, filters, history and frame statistics.
