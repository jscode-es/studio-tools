# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.3.0] - 2026-12-18

### Added
- `InteractionAnimator`: poses chosen by the height of the interaction point (Parameters or States mode), interaction applied on the grab (`OnInteractionGrab` / `OnInteractionEnd` animation events, with timeouts so it never gets stuck), hand IK with reach fade and optional head look for humanoids, events and gizmos.
- `IInteractionGate` and `Interactor.Gate`, `Interactor.Complete`: lets something delay when an interaction takes effect. Without a gate nothing changes.
- `InteractionPoseMath` and `InteractionPoseTimeline`: pure logic with tests.
- Editor: Inspector with checks, *Create an example Animator Controller*, *Add Interaction Animator*, *Create Pose Test Room* (also in the window, section 3).
- `InteractionPoint` shows the limits of *Approach Angle* when selected.

## [0.2.0] - 2026-12-17

### Added
- `InteractionPoint`: marks where the hand goes on an interactable. It gives a height, a side from which it can be used (`Approach Angle`), its own radius and the place where the prompt is shown. An object can have several; without any it behaves as before.
- `InteractionContext` and `InteractionGeometry`: height of a point above the player's feet, its height band (`Low`, `Mid`, `High`, `Overhead`, relative to the body height), the side the player approaches from (`Front`, `Back`, `Left`, `Right`), the angle and the distance. Pure functions with tests.
- `Interactor.BodyHeight`, `HeightThresholds`, `MinReachHeight` and `MaxReachHeight`, and `CurrentContext`, `CurrentPoint` and `CurrentAnchor` to read what the player is looking at.
- Scoring takes height into account: a point outside the vertical reach cannot be used, and among equals the one nearest the natural height wins.
- `InteractionPromptView.Placement`: `World` shows the prompt over the object it belongs to and follows it as the camera moves; `Screen` keeps the fixed prompt.
- `Interactable.PromptOffset`, `Points`, `HasPoints`, `TryEvaluate` and `GetFallbackAnchor`.
- Inspector: an Interaction points section with an Add button, and `GameObject > Studio > Interaction > Add Interaction Point`.
- Check: every point of an interactable is disabled.

### Changed
- *Set up the selected player* creates the prompt in World mode. Existing prompts keep their placement.
- The Interactor draws the vertical band it can reach when selected.

## [0.1.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- In a narrow window the kind column of the list hides.

## [0.1.0] - 2026-12-17

### Added
- `Interactable` component: a kind (custom, door, pickup, lever, talk), a prompt text, a hold duration, a priority, a reach, required keys (optionally consumed), a locked message, one-shot use, a highlight and four events (interacted, denied, state changed, focus changed). It can be driven from code (`TryInteract`, `SetActive`, `RestoreState`).
- Doors and levers move a target between two poses, by rotation or by sliding, with eased timing. The pose the object has in the scene is the closed one.
- Pickups give the player a key and are disabled (or destroyed) afterwards.
- `Interactor` component for the player: detection by look (ray from a camera) or by proximity (best candidate around the player, preferring what it faces), a layer mask, an own set of keys and C# events. The button must be released before it can use anything again, and a button already down when the aim changes never triggers the new target.
- `StudioInteractionInput`: the "use" button from the Input System (E and gamepad X), built in code. `IInteractionInput` lets any other source feed the interactor.
- `InteractionPromptView`: the prompt on screen ("E · Open", the reason when it is locked, and a bar while holding), built with UI Toolkit. It takes the look of the UI Kit when its style sheet is assigned.
- Interaction System window (`Studio/Gameplay/Interaction System`): sets up the selected player, turns the selected objects into interactables with defaults for each kind, and lists every interactable of the open scenes with its problems, a search and a "problems only" filter.
- Inspector for `Interactable` showing only the settings of its kind and the problems it has.
- Optional integrations that exist only when the other package is installed: `InteractableSound` (Audio Manager, `com.studio.sound`) and `InteractableSaveState` (Save System, `com.studio.save`).
- Editor tests for the hold, scoring, keys, prompts, door timing, the interactable behaviours and the checks.

### Notes
- The package does not depend on the UI Kit, the Audio Manager or the Save System. Each integration is a small assembly that compiles only when its package is present.
- Highlighting uses a material property block, so shared materials are never changed. Highlighted renderers leave the SRP Batcher while the player aims at them.
