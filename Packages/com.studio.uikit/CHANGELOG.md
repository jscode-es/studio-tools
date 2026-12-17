# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.2.0] - 2026-12-17

### Added
- Options menu connected to `StudioOptions`: audio volumes, resolution, quality, full screen, vertical sync, language, subtitles, look sensitivity and Y inversion, saved in `PlayerPrefs` and applied on every start.
- `StudioOptionsScreen` component that binds an options screen by element name; every control is optional.
- `IOptionsBridge`, `IOptionsStore` and `IOptionsLanguageSource` to connect other systems or store the options elsewhere.
- Optional bridges: Audio Manager (volumes) and Localization (language), enabled with version defines.
- `sk-dropdown` style for `DropdownField`.
- The Options template has the new controls and a Reset button, and the generator adds the Options Screen component to it.

## [0.1.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- Template cards wrap their button under the text when there is no room.

## [0.1.0] - 2026-12-17

### Added
- Theme `StudioKit.uss`: colours, spacing, corner radius, button height and font sizes as `--sk-*` variables, plus classes for panels, titles, labels, rows, buttons (primary, danger, small), sliders, toggles, progress bars, health bars, dialogs and tooltips. Light and dark editor themes do not apply: it is a runtime theme.
- Runtime (`Studio.Runtime.UIKit`, ships with the game): `StudioHealthBar` and `StudioDialog` (UXML elements), tooltips (`StudioTooltip.AttachAll`), `StudioScreenController` (binds buttons, sliders and toggles to UnityEvents, default focus, start hidden, optional pause of `Time.timeScale`, Back/Escape event), `StudioScreenSwitcher` with a screen history (`ScreenNavigator`) and `StudioScreenActions` (quit, load or reload a scene, open an http/https link).
- Keyboard and gamepad navigation through UI Toolkit's own navigation events, with a visible focus colour.
- UI Kit window (`Studio/UI and UX/UI Kit`): create a screen from five templates (main menu, pause menu, options, loading, component gallery), optionally adding a ready object (UI Document + Screen Controller) to the open scene, and edit the theme with colour and size fields.
- Theme overrides are saved in `Assets/_Project/UI/Theme/StudioThemeOverrides.uss` between marker comments; anything written outside the markers is kept. Shared Panel Settings are created in `Assets/_Project/UI/StudioPanelSettings.asset` (1920x1080, scale with screen size).
- Editor tests for the theme file (validation, write, parse, merge), the templates (well-formed UXML, bound names, style order, name sanitising), the screen history and the health bar numbers.

### Notes
- The generator never overwrites: if a screen with that name exists it reports it and changes nothing.
- Events of the generated Screen Controller (Play, Quit, Resume...) are connected by hand in the Inspector, because they depend on each game.
