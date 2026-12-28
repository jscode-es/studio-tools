# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [0.2.4] - 2026-12-28

### Fixed
- The third-person camera no longer goes through walls and roofs. When the player walked along a wall, the check started at the shoulder, already inside the wall, and a check that starts inside a collider does not see it. With a cave made of a single mesh that turned off the whole collision. The check now starts inside the player and has two steps: to the shoulder and then back to the camera.
- The near plane no longer cuts through a wall the camera is touching. `PlayerCamera` lowers the near clip of the camera to fit `CollisionRadius` when it is needed.

### Changed
- The camera goes back out little by little, and comes in without a jump when there is room for it.
- When a narrow place leaves the camera against the player, the body is hidden and keeps its shadow.

## [0.2.3] - 2026-12-22

### Fixed
- The third-person camera no longer jumps into the player when it runs towards the camera. The camera follows with a small delay, so the player's own capsule got between the pivot and the camera and was taken for a wall. The collision check now ignores the player and everything under it (`CameraCollision`).
- The same problem with Cinemachine: the rig sets `AvoidObstacles.IgnoreTag` to the tag of the player, and gives the player Unity's `Player` tag when it has none. Rigs that are already in a scene are fixed when the game starts.

## [0.2.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.2.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.

## [0.2.0]

### Added
- Optional Cinemachine bridge. With `com.unity.cinemachine` 3.1 or newer installed, the window offers **Use Cinemachine**: a pivot follows the player, a Cinemachine Camera follows the pivot (Hard Lock To Target in first person, Third Person Follow for the other kinds, with an orthographic lens for isometric) and a Cinemachine Brain goes on the camera. `PlayerCamera` then only reads the look input.
- `PlayerCamera.SetDrivesCamera` and `PlayerCamera.LookRotation` so another system can place the camera.
- Without Cinemachine nothing changes: the bridge assembly only compiles when the package is installed, and the window disables the option.

### Fixed
- The Cinemachine bridge used a collision setting that does not exist in Cinemachine 3 (`CameraCollisionFilter`). The third-person camera now turns on Cinemachine's own `AvoidObstacles` with the profile's collision radius.

## [0.1.0]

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
- Requires `com.unity.inputsystem`, and Active Input Handling set to Input System Package (New) or Both.
