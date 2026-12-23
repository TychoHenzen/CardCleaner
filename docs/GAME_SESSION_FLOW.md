# Game Session Flow

Read this when you touch `GameSessionService`, exploration or combat in `Scripts/Features/Deckbuilder`. Moved out of
CLAUDE.md, which keeps only the rules most tasks need. Notes about this area belong here.

The states and their decisions live in a plain `SessionDirector` (`Scripts/Features/Deckbuilder/Services/Session`,
behind `ISessionDirector`, built by `SessionDirectors.Create`), which `GameSessionService` holds as its model: starting,
advancing, pacing, seeding and resetting a session, the generation tracker and the progress it reports. The director
names no node. It asks for the game timer (`TimerWaitChanged`, `TimerStartRequested`, `TimerStopRequested`) and for
deferred calls (`AdvanceRequested`, `GenerationAdvanceRequested`, `ResetForNextSessionRequested`) through events, and
the node answers them: `SessionClock` is the `Timer` child that runs the timer and makes the deferred calls on its
owner,
`GenerationProgressBinding` hosts each generation's `GodotProgress` node and returns it as a `ProgressHost`. The node
calls `OnTimerTimeout`, `AdvanceSession`, `AdvanceForGeneration` and `ResetForNextSession` back, and `Close` when it is
freed. `SessionDirectorStartTest`, `SessionDirectorGenerationTest`, `SessionDirectorFlowTest` and
`SessionDirectorPacingResetTest` (`UnitTests/Features/Deckbuilder/Services/Session`) drive a whole session through
`SessionHarness`, which runs the deferred calls and the timer a frame at a time with no engine and
`SmallMapGenerator` as the map; `GameSessionServiceSceneTest` covers the node's wiring.

The deck builder cabinet works the same way: `DeckBuilderController` holds an `ICabinet` (`Cabinets.Create`, class
`Cabinet`, with `CabinetCycle` for its phase) and passes it what the slots and screens hold. It answers which press
resets, starts or is refused, which map kind the toggle switches to, which of the two map screens shows for the picked
kind and which screen a start or reset press works on (`CabinetView`, `CabinetScreen`), and what a session state
change means for the cabinet (`CabinetTest`). The controller only sets `Visible` and calls `ShowMapKind`,
`Initialize` and `Reset` on the screen the model names.

The `GameSessionService` manages the game loop through states: `WaitingForCards` -> `GeneratingMap` -> `Exploring` ->
`InCombat` -> `GeneratingLoot` -> `SessionComplete`. Key supporting systems:

- **IMapPipeline**: Gives the session the grid or irregular `IMapGenerator`, which creates a map influenced by card
  signatures
- **ExplorationAI**: A* pathfinding for autonomous exploration
  - Operates in two modes: `FrontierExploration` and `PathToEnemy`
  - Emits events for path updates, visited tiles, player movement, and enemy encounters
- **FrontierExplorationBehavior**: Intelligent exploration using frontier expansion
  - Tracks seen vs. visited tiles using visibility checking
  - Automatically marks trivially visible tiles as visited
- **IVisibilityChecker**: Interface for line-of-sight calculations with configurable vision range (default 5)
- **SimpleCombatSystem**: Turn-based combat using card signatures

**Debug Visualization**: Overlay layer system allows non-destructive visualization of exploration data (current path,
target tile, visited tiles).

**Key Exploration Events**: `PathUpdated`, `VisitedCellsUpdated`, `PlayerMoved`, `EnemyEncountered`, `EnemySpotted`
