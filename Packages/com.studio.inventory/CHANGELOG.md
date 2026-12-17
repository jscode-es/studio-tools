# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [0.1.1] - 2026-12-17

### Fixed
- `ItemCommands` uses `#if UNITY_EDITOR || DEBUG` instead of the deprecated `DEVELOPMENT_BUILD` (warning UAC0009).

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.0] - 2026-12-17

### Added
- `ItemDefinition` asset (`Assets/Create/Studio/Item`): id, display name, description, icon, category, rarity, weight, stack size, equipment slot and value. `ItemDatabase` asset with every item of the game, found by id; the one named `StudioItemDatabase` in a Resources folder is the default.
- `Inventory` component for a player, a chest or a shop: a bag limited by a number of slots, by total weight, by both or by neither; stacking up to each item's stack size; and named equipment slots (Head, Body and Weapon by default). Items can be given as starting items.
- The rules live in `InventoryModel`, a plain C# class with no Unity objects: adding returns how many fit (partial adds are normal), removing, equipping with swap, unequipping, moving between slots (move, merge or swap) and a snapshot that can be saved and restored. Items that no longer exist, or no longer fit, are dropped on restore and counted.
- `InventoryView`: the inventory on screen built with UI Toolkit (grid with icons, rarity frames and stack counts; equipment; details of the selected item; Equip, Unequip, Move and Discard). It takes the look of the UI Kit when its style sheet is assigned. `InventoryInput` opens it with Tab, I or the gamepad's select button, moves the selection with the arrows or the d-pad and equips with Enter or the south button.
- Inventory window (`Studio/Gameplay/Inventory`): creates items with an id made from their name, lists the database with a search and a "problems only" filter, adds the project's items that are missing from the database, removes empty entries, sets up the selected player and turns the selected objects into pickups.
- Item checks: missing, invalid or repeated ids, missing names and icons, and equipment that stacks.
- Optional integrations that exist only when the other package is installed: `InventoryPickup` (Interaction System; an Interactable that puts an item in the inventory and is refused, staying in the world, when the inventory is full), `InventorySaveState` (Save System; saves the bag slot by slot and the equipment) and the commands `give`, `take`, `clear`, `items` and `bag` for the Debug Console.
- Editor tests for the rules, the snapshots, the ids, the database, the checks and the component.
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- In a narrow window the id column of the list hides, and the kind column too in a very narrow one.

### Notes
- The package does not depend on the UI Kit, the Interaction System, the Save System or the Debug Console. Each integration is a small assembly that compiles only when its package is present.
- Item ids are stored in saves: never change one after the game has shipped.
