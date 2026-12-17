# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [0.1.1] - 2026-12-17

### Fixed
- Added the Unity `.meta` files that were missing, so the package works when it is installed from Git (a read-only package cannot generate them). `0.1.0` was published without them: use `0.1.1` or newer.

## [0.1.0] - 2026-12-17

### Added
- Animation window (`Studio/Animation/Animation`) with three tabs, built on the native Animator and animation assets, with no external dependencies.
- Animator Controller validator: states without a clip (placeholder names such as Empty are ignored), parameters that do not exist, parameters nothing uses, transitions whose conditions contradict each other (booleans, float ranges, integers with excluded values, Equals/NotEqual), unreachable states (default and entry states, Any State, sub state machines), transitions with no condition and no Exit Time, and clips whose loop does not match the state name. Muted transitions and synced layers are skipped. The project is scanned a few controllers per editor tick, so the editor stays responsive. The rules are plain C# over a model of the controller, with tests.
- Animation event editor with search over clip names, function names and string parameters: edit time, function and string, float and int parameters, add, remove and sort events, and save. Events are checked before saving (function present, time inside the clip, no duplicates). Clips in model files are saved through the model's import settings; `.anim` clips are saved in place with Undo.
- Batch import presets: `AnimationImportPreset` asset (rig type, name rules for loop and in-place root motion, defaults), preview of the changes per model file, and apply with confirmation.
- Runtime (included in builds): `AnimationEventActions` turns animation events into spawned effects and UnityEvents by key, with `EventFired` for custom logic; `AnimatorProbe` finds, describes and drives Animators by name.
- Optional integrations that exist only when the other package is installed: `AnimationEventSound` (Audio Manager), the commands `anim`, `anim-play` and `anim-set` (Debug Console), and a pre-build check for the Build Manager that validates every controller (errors block, warnings do not).
- Editor tests for the validator, the condition solver, the name rules, the event rules, the import rules and the boolean parser.
- Documentation for the documentation viewer: README, validator rules page and the declared window screenshot (`Documentation~/screenshots.json`).
