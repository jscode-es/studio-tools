# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.8.2] - 2026-12-18

### Fixed
- Project Settings > Studio: the sections of the modules were drawn on top of each other (fields, labels and notices overlapping, heights collapsed). The page now scrolls inside its own scroll view and its sections keep their natural height.

## [0.8.1] - 2026-12-18

### Fixed
- Module Manager: it no longer offers a version that cannot be installed. The catalog is read from the main branch, and a release is merged before its tags are pushed, so a module could be listed at a version whose tag did not exist yet (Package Manager error "Could not clone ... Make sure [tag] is a valid branch name, tag or full commit hash"). The window now asks the remote for its tags (`git ls-remote --tags`, one call) and installs the newest version that has a tag; when the catalog version has none, the card says "Latest published X (version Y is not published yet)", or hides Install when no version is published. If the tags cannot be read (offline, local catalog file) it behaves as before.
- Module Manager: a failed install now explains that a temporary GitHub error (for example HTTP 503, visible in `Logs/upm.log`) is solved by waiting and pressing Refresh.

### Added
- `StudioCatalog.ParseTagList`, `StudioCatalog.TryGetPublishedVersion` and `GetInstallUrl(entry, version)`, with tests.

## [0.8.0] - 2026-12-18

### Added
- **Commands** (`Studio > QA and Debug > Commands`): Studio operations that run without opening their windows. `IStudioCommand` (id, description, effect `ReadOnly`/`Additive`/`Destructive`, arguments) is discovered like a module; `StudioCommands.Run` checks the call (unknown or missing arguments, `confirm` for destructive commands, exceptions) before and after the command runs, and answers with a `StudioCommandResult` (status, message, JSON data). Plain C# with tests: `StudioCommandArgs`, `StudioCommandRequest`, `StudioJson`, `StudioRecord`.
- Built-in commands: `commands.list`, `modules.list`, `health.run`, `health.fix` and `search`. Commands also appear in the global search.
- **`StudioBatch.Run`**: runs a command from the Unity command line (`-executeMethod Studio.Editor.Core.StudioBatch.Run -studio-command <id> -studio-args "..." -studio-output <file>`), writes the JSON answer and exits with 0 (success), 1 (failed), 2 (wrong usage) or 3 (not found).
- **Unity CLI bridge** (`Editor/Pipeline`, compiled only when `com.unity.pipeline` 1.0.0 or newer is installed): `unity command studio list|describe|run`, which `unity mcp` shows to AI agents as `studio_list`, `studio_describe` and `studio_run`.
- Documentation page `commands-and-cli.md`.

## [0.7.0] - 2026-12-17

### Added
- **Interface density** (`StudioInterfacePreferences`, `StudioDensity`): Comfortable or Compact spacing for every Studio window, chosen in Project Settings > Studio > Interface. It is a personal preference (saved in the editor preferences, not in the project) and applies to open windows at once through `StudioTheme.Apply`.
- **`StudioStateView`**: one element for the loading, empty and error states, with an optional action button, an optional Cancel button and an optional progress bar. The Dashboard uses it for "No modules installed" with an "Open Module Manager" button.
- **`StudioToolbar`**: a fixed bar of buttons, a search field and toggles that stays above the scrolling content. The Health window uses it.
- **`StudioSections`** and **`StudioTextFilter`**: filter the collapsible sections of a page by their titles and texts; sections that match open, and the ones the user had open or closed come back when the search is cleared. The Studio page of Project Settings has a search box.
- **Recents, favourites and saved presets per tool** (`StudioToolStateStore`, `StudioToolState`): stored for each person in `UserSettings/StudioToolState.json` (not committed). The Dashboard shows Favorites (star button on every card) and Recent. A file that cannot be read is kept as `.bad`, never overwritten silently.
- **Shortcuts** (`Studio > Help > Shortcuts`): lists the keyboard and mouse shortcuts of every installed tool, with a search box. A tool declares its own by implementing `IStudioShortcutSource`.
- Documentation page `interface-guidelines.md`.
- **`StudioInspector`**: builds a component Inspector that shows what is wrong with the component above its normal fields (missing references, settings with no effect, duplicates), with the same look and refresh in every module. `StudioInspector.Build(editor, report => ...)` runs the checks when the Inspector opens and twice a second, and only redraws when a message changes.
- `StudioInspectorReport`, `StudioInspectorMessage` and `StudioMessageSeverity` (Info, Warning, Error): plain C# so a component's checks can be tested without an editor. Messages come out with the most serious first.
- Documentation page `inspector-warnings.md`.

## [0.6.0] - 2026-12-17

### Added
- **Health** (`Studio > QA and Debug > Health`): runs the pre-build checks of every module in one window, one check per editor tick, with Run all, Cancel, per-check Run, an Open button for the module that owns each check, a filter and a problems-only toggle. A check that throws is reported as crashed and does not stop the others. The runner (`StudioHealthRunner`) is plain C# with tests.
- `IStudioPreflightFix`: a check can offer a safe repair; the Health panel shows its button and runs the check again afterwards. Scenes ("Sync Build Settings") and World Streaming ("Enable cell scenes in the build") use it.
- Global search: the "studio:" provider of Unity's Search window finds modules, settings, documentation and checks by name, keywords and description. `IStudioSearchSource` lets any package add its own results; `StudioSearch` (matching and ranking) is plain C# with tests.
- Documentation page `health-and-search.md`.

## [0.5.0] - 2026-12-17

### Fixed
- Compile error CS0104 in `StudioHelpButton`: `PackageInfo` was ambiguous between `UnityEditor.PackageInfo` and `UnityEditor.PackageManager.PackageInfo`.

### Added
- `Studio > Help > Documentation`: a window with a list of sections on the left (one per installed package, grouped by category, with a search field) and the page on the right, with its screenshots. It reads the `README.md`, the `Documentation~/*.md` pages and the `CHANGELOG.md` of every installed `com.studio.*` package.
- A **?** button in the corner of every Studio window that opens the documentation of its package. `StudioTheme.Apply` adds it, so a module needs no code.
- **Capture screenshots**: opens every tool that lists a screenshot in `Documentation~/screenshots.json` and saves a picture of its window into the package.
- `MarkdownParser`, `MarkdownInline`, `DocIndex`, `DocPackages` and `StudioDocumentationRequest` in the core, with editor tests, including a test that fails when an installed package has no README or a screenshot that is not declared.
- Documentation page `writing-documentation.md`: what a package must document and how to capture its windows.

## [0.4.0] - 2026-12-17

### Changed
- `StudioResponsive` and `StudioWidthClass`: `StudioTheme.Apply` now marks the window root with `studio-window`, plus `studio-narrow` below 560 px and `studio-compact` below 380 px. Modules use these classes to adapt their layout.
- Shared responsive style classes: `studio-row` (a row that wraps), `studio-grow`, `studio-text`, `studio-ellipsis`, `studio-fixed` and `studio-hide-narrow`.
- Editor tests for the width breakpoints and the vertical-only scroll views.

## [0.3.0] - 2026-12-17

### Added
- `IStudioPreflightCheck` and `StudioPreflightResult`: checks that run before a build and can stop it. Modules contribute them without referencing the Build Manager; `StudioPreflightChecks.Discover()` finds them with `TypeCache`.
- Editor tests for the pre-build check ordering and result.

## [0.2.0] - 2026-12-17

### Added
- Studio page in Project Settings (`Project/Studio`, also `Studio/Settings/Studio Settings`). Modules contribute their own block by implementing `IStudioSettingsSection`; sections are discovered automatically and ordered by `Order`.
- `StudioSettingsSections` to discover and order the sections.

### Changed
- Module and settings-section discovery share one `TypeCache`-based helper.

## [0.1.0] - 2026-12-17

### Added
- UPM package `com.studio.tools` with Editor-only assemblies (`Studio.Editor.Core`, `Studio.Editor.UI`).
- Studio menu layout (`StudioMenuPaths`, `StudioMenuPriority`) and category catalogue.
- Module contract `IStudioModule` with automatic discovery through `TypeCache` and `StudioModuleRegistry`.
- Dashboard window (UI Toolkit) with search, grouped module list, empty and error states.
- Help module with the About Studio window.
- Shared USS theme compatible with the light and dark editor themes.
- Module Manager (`Studio/Settings/Module Manager`) that installs, updates and removes module packages from the shared catalog, without blocking the editor.
- Module catalog (`catalog/modules.json`), `StudioCatalog` parser with validation, and `StudioVersion` (SemVer).
- Editor tests for the registry, the category catalogue, SemVer and the catalog.
