# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- Project Explorer (`Studio/Assets/Project Explorer`): scans `Assets/` a few assets per editor tick (with a cancel button) and answers three questions. **Used by** shows what uses the selected asset and what it uses. **Unused** lists the assets that no scene reaches, with sizes, a filter and a move-to-trash button that asks for confirmation. **Duplicates** lists files with exactly the same content, how much they waste and which copy is used the most.
- Settings in `Project Settings > Studio > Project Explorer`: ignored extensions and folders (scripts, plugins, Editor and Settings folders by default), assets that are always in use, whether every scene counts as used, and the smallest file compared for duplicates. Resources and StreamingAssets count as used.
- Editor tests for the reference graph, the filters, the unused finder and the duplicate scan.

## [0.2.3] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.2.2] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- Result messages wrap; the severity column keeps its size.

## [0.2.1] - 2026-12-17

### Fixed
- The Asset Validator window no longer logs "Start() can not take parameters": its `Start` method clashed with a Unity message name and is now `BeginRun`.

## [0.2.0] - 2026-12-17

### Added
- Pre-build check (`AssetValidatorPreflightCheck`): validates the whole project before a build and stops it when there are errors. Warnings and info findings are only counted. Requires core 0.3.0.

### Changed
- Asset listing moved to `ProjectAssetEnumerator`, shared by the window and the pre-build check.

## [0.1.0] - 2026-12-17

### Added
- Asset Validator window (`Studio/Assets/Asset Validator`) that checks the whole project or the selected folder without blocking the editor.
- Rules: naming prefixes and safe characters, texture Max Size and compression, Read/Write on textures and models, assets in the Assets root, broken references and missing scripts.
- Automatic fixes (rename, texture Max Size, texture compression) per row or for all visible issues, with confirmation for the bulk action.
- Settings section in `Project Settings > Studio`, stored in `ProjectSettings/StudioAssetValidator.asset`.
- Reference check reads one YAML document at a time and skips hidden objects, stripped stubs and ScriptableObjects whose script belongs to a Unity package, so a clean URP template reports no errors.
- Editor tests for the rules, the reference scanner, the validation run and the fixer.
