# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.3] - 2026-12-17

### Changed
- Documentation: a section explains what the encryption protects (casual editing, damaged or altered files) and what it does not (a determined player, because the passphrase ships inside the game), and what that means for the game's design.

## [0.1.2] - 2026-12-17

### Fixed
- `SaveCommands` uses `#if UNITY_EDITOR || DEBUG` instead of the deprecated `DEVELOPMENT_BUILD` (warning UAC0009).

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- Tabs, toolbar and detail buttons wrap; the status column shrinks in a narrow window.

## [0.1.0] - 2026-12-17

### Added
- Runtime (`Studio.Runtime.Save`, ships with the game): `StudioSave` facade and the `SaveService` engine with save slots, versioned JSON saves, migrations, read-back verification before writing, a `.bak` copy of the previous file and a fallback to it when the main file is damaged.
- Optional encryption (AES-256-CBC with HMAC-SHA256, PBKDF2 keys) that detects damaged or altered files.
- Autosave with rotation between several slots, counted in real time.
- `Saveable` component with a unique id, `SaveableState<T>` base class for a game's own data, `SaveableTransform`, and `ISaveSection` for data that does not belong to a scene object.
- Slot names are restricted to letters, digits, `_` and `-` so they cannot reach other folders.
- `SaveSettings` asset (`Assets/_Project/Resources/StudioSaveSettings.asset`) with data version, folder, pretty print, encryption and autosave.
- Debug Console commands `save`, `load`, `wipe` and `slots` in an optional assembly that only compiles when `com.studio.debug` 0.1.0 or later is installed.
- Editor (`Studio/Gameplay/Save System`): a window to list, duplicate, delete and edit saves without entering the game (raw JSON edits are validated, read back and keep a backup), and a Scene tab that lists the Saveable objects of the open scenes and fixes missing or duplicated ids with Undo.
- Inspector for `Saveable` that shows the components that will be saved and warns about missing or shared ids.
- Settings page in Project Settings > Studio, and a pre-build check for the Build Manager (encryption without a passphrase, settings outside Resources, missing or duplicated Saveable ids).
- Editor tests for slot names, the cipher, the serializer, migrations, the save service, autosave rotation, id validation, formatting, saveable objects and the id repair tools.

### Notes
- Only objects that exist in the scene are saved and restored. Objects created while playing belong in an `ISaveSection`.
