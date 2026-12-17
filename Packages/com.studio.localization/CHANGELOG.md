# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.0] - 2026-12-17

### Added
- Localization window (`Studio/Localization/Localization`) on top of the Unity Localization package (`com.unity.localization` 1.5, declared as a dependency). Languages tab: percentage translated per language across every string table, with the missing and empty texts listed and filtered by language. Keys tab: search over keys and texts with a table filter, and "Find unused keys", which reads scenes, prefabs, assets and scripts a few files per editor tick and marks the keys nothing refers to. CSV tab: export one table or all of them, and import with a report of what would change before anything is written, applied as one undoable step. Scene texts tab: finds hand-typed uGUI and TextMeshPro texts without a Localize String Event, and UI Toolkit labels in a UXML that no Localized UI Text entry covers.
- CSV format for translators: one file per table, a `Key` column and one column per language; comma or semicolon separator on export, detected on import. Empty cells are ignored, so an import never erases a text. See `Documentation~/csv-format.md`.
- Runtime (included in builds): `LocalizedUiText` connects UI Toolkit text elements to localization keys and follows language changes and rebuilt screens; `LanguageSelector` switches the language, lists the available ones and remembers the choice (PlayerPrefs by default, replaceable with `LanguageSelector.Store`), restoring it at startup; `LanguageDropdown` turns a `DropdownField` into a language selector; `MissingKeys` lists the keys of a table without a translation.
- Optional integrations that exist only when the other package is installed: `LanguageSaveState` (Save System; saves the language in the slot), the commands `lang` and `missing-keys` (Debug Console) and a warning-only pre-build check for the Build Manager that reports incomplete languages.
- Editor tests for the CSV reader and writer, the language status, the CSV import plan, the unused-key and UXML scans, the key search and the language matcher.
- Documentation for the documentation viewer: README, CSV format page and the declared window screenshot (`Documentation~/screenshots.json`).
