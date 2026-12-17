# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.2.0] - 2026-12-17

### Added
- Build Size window (`Studio/Build and Deploy/Build Size`): what makes a build big, by category, folder, asset and output file, with a bar per row and a search box. Pick another build to compare with and see what grew, shrank, appeared or disappeared, by category and by asset. Export to CSV.
- Every successful build made with the Build Manager now saves its sizes in `Library/StudioBuildSize/` (last 30 builds) and a copy next to the build (`studio-build-size.json`).
- The Console shows how much the build grew or shrank compared with the previous build of the same profile and platform.
- Editor tests for the size analysis, comparison, categories and CSV export.

## [0.1.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- The Build button fills the row in a narrow window.

## [0.1.0] - 2026-12-17

### Added
- Build Manager window (`Studio/Build and Deploy/Build Manager`): pick a profile, bump the version and build with one click.
- Build profiles stored in `ProjectSettings/StudioBuildManager.asset` (platform, scenes, extra scripting defines, development and debugging options), shared through Git. Two starter profiles: Windows Dev and Windows Release.
- Automatic build numbering and the standard output layout `Builds/<Platform>/<version>-b<number>`. A build never overwrites an existing folder.
- Pre-build checks: runs every `IStudioPreflightCheck` found (for example the Asset Validator) and stops the build on errors. Requires core 0.3.0.
- Build report (`studio-build-report.json` next to each build) with size, duration, warnings and pre-build results, plus a local history of the last 20 builds.
- Command-line entry point `Studio.Editor.Modules.BuildManager.BuildCommandLine.Build` with `-studioProfile "<name>"` and exit codes 0, 1 and 2.
- Settings section in `Project Settings > Studio` (output folder and next build number).
- Editor tests for versions, the build planner, the runner, reports, history, profiles and command-line arguments.
