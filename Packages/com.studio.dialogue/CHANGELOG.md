# Changelog

## [Unreleased]

## [0.1.0]

### Added
- The **Dialogue Trigger** Inspector shows what is wrong with the component above its fields, using `StudioInspector` from the core. Needs `com.studio.tools` 0.7.0.
- `DialogueGraph` with Line, Choice, Branch, Action and End nodes, conditions and actions, and optional Localization keys.
- `QuestDefinition` with Manual, Collect and Counter objectives, rewards and auto-complete.
- Pure, tested `QuestLog` and `DialogueSession`; `QuestManager`, `DialogueRunner`, `DialogueView`, `QuestTrackerView` and `DialogueTrigger`.
- `DialogueDatabase` in Resources to find dialogues and quests by id.
- Optional integrations: Inventory, Unity Localization, Save System, Interaction System (`DialogueInteractable`) and Debug Console (`quests`, `quest-start`, `quest-complete`, `quest-fail`, `quest-progress`, `quest-event`, `flag`, `talk`).
- Studio > Gameplay > Dialogue and Quests window with Dialogues, Quests, Problems and Setup tabs, graph and quest inspectors, validator, settings section and build preflight check.
