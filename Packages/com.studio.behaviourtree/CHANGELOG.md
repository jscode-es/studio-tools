# Changelog

All notable changes to this package are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.2.0] - 2026-12-17

### Added
- The **Behaviour Tree Runner** Inspector shows what is wrong with the component above its fields, using `StudioInspector` from the core. Needs `com.studio.tools` 0.7.0.
- Sensors: **Hear Noise** (with `NoiseEmitter`, `NoiseBus` and a bounded `NoiseLog`; each noise is heard once, hearing and wall muffling are adjustable), **Can See Target** and **Remember Target** (last known position that is forgotten after a while).
- Utility nodes: **Timeout**, **Retry**, **Chance**, **Compare Number** and **Random Selector**.
- Plain C# helpers (`SightMath`, `TargetMemory`, `BtUtilityMath`) with tests.

## [0.1.2] - 2026-12-17

### Added
- Screenshot of the window in the documentation viewer, declared in `Documentation~/screenshots.json`. Take it with `Studio > Help > Documentation > Capture screenshots`.

## [0.1.1] - 2026-12-17

### Changed
- Responsive layout: rows of buttons and fields wrap onto several lines, text wraps instead of being cut, and the window never needs a horizontal scroll bar.
- In a narrow window the node panel moves under the canvas. Blackboard entries wrap their value onto a second line.

## [0.1.0] - 2026-12-17

### Added
- Runtime (`Studio.Runtime.AI.BehaviourTree`, ships with the game): `BehaviourTreeAsset` (nodes stored by reference plus the starting blackboard), `BehaviourTreeRunner` component (works on its own copy of the asset, optional tick interval, `Triggered` event and `OnTrigger` UnityEvent) and `Blackboard` (bool, int, float, Vector3 and object values; positions from Vector3, Transform, Component or GameObject).
- Nodes: Root, Sequence, Selector, Parallel (require all or require one), Inverter, Succeeder, Repeater, Cooldown, Wait, Log, Trigger, Has Value, Check Flag, Set Flag, Check Distance, Move To (NavMeshAgent), Look At, Detect Target (view cone, layers and line of sight), Pick Random Point and Pick Flee Point.
- Your own nodes: derive from `BtNode`, override `OnUpdate`, add `[BtNode("Name", "Category", "Description")]`. They appear in the editor's Add node menu without any registration.
- `BtGraph`: connection rules (one parent, child limits per node type, no loops, the Root takes no parent), node removal, ordering children left to right and automatic layout.
- `BehaviourTreeValidator`: missing or duplicated Root, empty composites and decorators, unconnected nodes, nodes with two parents, loops, dangling children, undeclared or duplicated blackboard keys and each node's own settings problems.
- Editor (`Studio/AI/Behaviour Tree`): a canvas built with UI Toolkit (no experimental GraphView) to add, drag, connect, disconnect and delete nodes with Undo/Redo, pan and zoom, auto layout and frame all; a side panel with the node's settings, the blackboard and the list of problems (click one to show its node).
- Live debugging in Play Mode: nodes are coloured by what they did in the last ticks (running, success, failure), running connections are highlighted and the blackboard values of the followed NPC are listed. The editor follows the selected object, or any runner using the open tree.
- Inspector of the tree asset with an "Open in the Behaviour Tree editor" button.
- Editor tests for the nodes' execution, the graph rules, the blackboard, the validator, the asset (including a copy that keeps node types and state) and the node catalogue.

### Notes
- Double-clicking a tree asset does not open the editor yet: use the button in its Inspector or the `Studio > AI > Behaviour Tree` menu.
