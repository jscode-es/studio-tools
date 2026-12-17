# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [0.1.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- Clip rows wrap their names.

## [0.1.0] - 2026-12-17

### Added
- Character Setup window (`Studio/Characters/Character Setup`): model, import rules, animations, prefab and validation in one place. Editor only, apart from the optional driver below.
- `CharacterImportRules` asset: rig (Auto, Humanoid or Generic), scale, animation compression, blend shapes, cameras, lights, root motion (in place or from clips), clip renaming and the height range used by the validation.
- Clip roles found from the words of the name (Idle, Walk, Run, CrouchIdle, CrouchWalk, Jump, Fall, Land, Attack, Hit, Death, Interact), clip names following the studio convention, and loops set by role. Clips with a useless name (`mixamo.com`, `Take 001`) take the name of their file, and repeated names are numbered.
- Animator Controller generated from a locomotion template (blend tree on speed, crouch, jump, fall, land and trigger actions) with only the states that have clips. The blend follows the speeds of a Character Controller profile when one is given. An existing controller is never overwritten.
- Prefab builder for a player (CharacterController or capsule) or an NPC (capsule, NavMeshAgent and, when installed, Behaviour Tree Runner), built in a private scene.
- Validation of the avatar, the required humanoid bones, the height and the loops of the clips.
- `PlayerAnimatorDriver` (only when `com.studio.controller` is installed) that feeds the Animator from a `PlayerController` found in a parent, so a character prefab works as the model of a Character Controller player.
- Editor tests for the roles, names, loops, locomotion plan, checks, capsule fit and the real generation of the controller.

### Notes
- Import rules are applied only with the button, after a confirmation, because Unity reimports the files.
