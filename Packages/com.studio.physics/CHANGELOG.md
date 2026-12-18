# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [0.1.1] - 2026-12-18

### Removed
- The Debug Console command `timescale`: the console already has one (same behaviour: 0 to 100), so both registered the same name and the console warned about the duplicate. `physics` and `colliders` stay.

## [0.1.0] - 2026-12-17

### Added
- Physics window (`Studio/Physics/Physics`) with four tabs, built on the native 3D physics (PhysX) APIs.
- Layer presets: `PhysicsLayerPreset` asset with the names of layers 8 to 31 and the whole collision matrix. The window previews every layer and collision pair that would change, with warnings and errors (duplicate names, names made only of spaces), asks for confirmation before changing the project settings and can revert the last application (Unity does not expose these settings to Undo). A starter preset (Player, Enemy, NPC, Environment, Prop, Projectile, Pickup, Trigger) and "save this project as a preset" are included.
- Validator over the open scenes, a few objects per editor tick: concave Mesh Colliders on triggers or moving Rigidbodies, Rigidbodies without colliders, negative and non-uniform scales, animated static colliders, moving Rigidbodies marked Batching Static, triggers in scenes with nothing that can enter them, and extreme masses. The rules are plain C# over a snapshot, with tests.
- Physics material presets (Ice, Rubber, Metal, Wood, Concrete, Mud, Frictionless) that can be created as assets and assigned to the colliders of the selection with Undo.
- Physics Debugger component (Editor-only drawing): colliders by kind and state, active triggers, contact points (Play mode) and queries made through `PhysicsDebug.Raycast`, `SphereCast` and `Linecast`, with layer and kind filters.
- Pre-build check for the Build Manager (errors block, warnings do not) and a settings page in **Project Settings > Studio**.
- Optional Debug Console commands `physics`, `timescale` and `colliders`.
- Editor tests for the collision matrix, the layer plan, the starter layers, the validator rules and the material presets.
- Documentation for the documentation viewer: README, validator rules page and the declared window screenshot (`Documentation~/screenshots.json`).
