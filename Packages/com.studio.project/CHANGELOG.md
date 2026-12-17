# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.0] - 2026-12-17

### Added
- Project Setup window (`Studio/Project/Project Setup`) that compares the project with the studio's standard folder structure and creates the missing folders without touching existing content.
- Template cleanup: removes the Unity URP template tutorial (to the Trash) and moves its scenes, settings and input actions into `Assets/_Project`, listing the changes and asking for confirmation first.
- Optional `StudioProjectStructureAsset` to override the standard structure per project.
- Editor tests for the structure definition, the analysis, the folder creation and the template cleanup.
