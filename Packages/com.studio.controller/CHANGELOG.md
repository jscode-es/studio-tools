# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- Character Controller window (`Studio/Gameplay/Character Controller`) that creates a complete player in the open scene as one Undo step: body, input, controller and camera. An existing main camera is reused.
- Five kinds of player: first person, third person (orbit with shoulder offset and wall collision), top-down, isometric (orthographic) and side-scroller (2.5D, one axis).
- `ControllerProfile` asset with movement, capsule and camera settings, recommended values per kind, validation of suspicious values and an inspector with a confirmed reset.
- Movement: walk, run, crouch with headroom check, jump with coyote time, jump buffer, short jumps and air jumps, gravity with fall multiplier, slope limit with sliding, step height and moving platforms (position and yaw).
- `MotorSimulator`, the movement rules with no Unity objects, so they run the same in tests and in the game.
- `StudioPlayerInput`, keyboard, mouse and gamepad through the Input System with actions built in code; `IPlayerInput` to plug other sources.
- Animation-friendly state on `PlayerController`: velocity, normalized speed, grounded, crouching, sliding and `Jumped` and `Landed` events.
- Editor tests for the motor, the movement and camera maths, the profiles and the player factory.

### Notes
- Cinemachine is not used: the camera is Studio's own `PlayerCamera`. An optional bridge is a future improvement.
- Requires `com.unity.inputsystem`, and Active Input Handling set to Input System Package (New) or Both.
