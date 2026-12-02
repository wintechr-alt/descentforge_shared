# Flow Chart Upgrade Plan

Target: upgrade the existing HTML/JS trigger flow chart so it groups triggers under the objectives they serve, supports puzzle clusters, and works on any map the editor can open, including maps built by hand rather than by the generator.

This document is written for an AI agent that will read it and make the changes in the local repository. Work through the phases in order. Each phase lists the files to touch, the behavior to build, and how to verify it.

---

## 0. Ground rules

- **Do not rely on naming conventions.** Map files may use any variable or trigger names. Behavior (what a trigger consumes and produces) decides grouping, never the name.
- **The editor is the data source.** The map is already loaded in the editor with its triggers and objectives. The chart reads that live state through the editor's existing data interface. Do not read, parse, or fetch a `.dmap` file from disk. Do not write chart state back into the map.
- **Recompute on change.** When the editor's trigger or objective data changes, the chart recomputes. Never cache assignments across edits.
- **Assignment is a pure function.** Given the same map, the output is always the same. No hidden state.
- **Every inferred decision must be explainable.** Each trigger's placement carries a reason string and a confidence level (see section 3).
- **Keep the existing card UI.** Reuse the current card, dot handle, and edge rendering. Add layers around them rather than replacing them.
- **Test against the two reference maps** in section 7 before calling anything done.

---

## 1. Data model

Create a normalized in-memory model built from the editor's loaded map data. The rest of the code works only on this model. Read the data through the editor's existing accessor (the same one the editor uses to render its trigger and objective lists). If no accessor exists, add a read-only one that returns the current map object, and do not change how the editor stores data.

### 1.1 Normalized trigger

```
Trigger {
  id: string
  name: string
  once: boolean
  event:      { kind, params }            // raw event
  conditions: [{ kind, params }]          // raw conditions
  actions:    [{ kind, params }]          // raw actions
  consumes:   [Key]                       // what this trigger listens to (see 1.3)
  produces:   [Key]                       // what this trigger writes (see 1.3)
  objective:  string | null               // assigned objective id (section 3)
  confidence: "explicit" | "inferred" | "shared" | "unassigned"
  reason:     string                      // human-readable placement reason
  cluster:    string | null               // puzzle cluster id, if any (section 5)
}
```

### 1.2 Normalized objective

```
Objective {
  id: string                // stable id: "obj-<index>" plus the raw objective id
  kind: string              // raw objective id, e.g. collect_keys, read_lectern
  text: string              // the text players see
  params: object
  optional: boolean
  order: number             // lane order (section 2)
  anchors: [Key]            // keys that start/advance this objective
  closers: [Key]            // keys that complete it
}
```

### 1.3 Keys

A Key is a typed reference that links a producer to a consumer:

| Key kind | Produced by | Consumed by |
|---|---|---|
| `var:<name>` | `setVariable`, `addVariable`, `askYesNo` (var) | `varChanged`, `variableAbove`, `variableEquals`, `varEquals`, `varNotEquals` conditions |
| `group:<name>` | `spawnGroup`, `revealTiles` | `groupDefeated`, `spawnGroup` |
| `int:<index>` | `unlockDoor`, `hideObject`, `setInteractable`, `outlineObject` | `interacted`, `doorOpened`, `choiceMade` |
| `obj:<index>` | `goToObjective` | `objectiveComplete` (see open question 9.1) |
| `choice:<index>:<option>` | `showChoice` (opens), `choiceMade` (picks) | `choiceMade` |

Edges are created when a producer key matches a consumer key on another trigger. Each edge stores its key so the UI can label it.

### 1.4 Actions and events to support

Add all of these. Unknown kinds must not crash the parser; they are preserved as-is and shown as "unrecognized" on the card.

- **Events:** `mapStart`, `interacted`, `doorOpened`, `groupDefeated`, `variableAbove`, `variableEquals`, `varChanged`, `everyNRounds`, `objectiveComplete`, `objectiveIs`, `choiceMade`.
- **Conditions:** `varEquals`, `varNotEquals`.
- **Actions:** `setVariable`, `addVariable`, `spawnEnemyAt`, `spawnGroup`, `revealTiles`, `removeEnemy`, `damageEnemy`, `healEnemy`, `addWeakness`, `addResistance`, `damageHeroes`, `unlockDoor`, `hideObject`, `setInteractable`, `outlineObject`, `focusCamera`, `resetCamera`, `clearHighlights`, `wait`, `showMessage`, `showChallenge`, `showChoice`, `askYesNo`, `setObjectiveText`, `goToObjective`, `giveGold`, `winEncounter`.

---

## 2. Objectives and lane order

### 2.1 Reading objectives

Read `objectives.primary` in list order, then `objectives.optional`. Each becomes an Objective node (section 1.2). `failConditions` are shown as a footer note, not as a lane.

### 2.2 Lane order

Use this order, first rule that applies wins:

1. **Phase chain (explicit):** if `goToObjective n` actions exist, they define transitions. Order objectives by the sequence of transitions.
2. **Primary list order:** otherwise use the order of `objectives.primary`. This is reliable for maps with a clear sequence.
3. **Connected components:** only if no objectives are defined. Name each component by its strongest anchor.

Optional objectives always sit in their own lane beside the primary sequence, never in the main chain.

### 2.3 Lanes in the output

Left to right: Setup, then primary objectives in order, then optional objectives, then Victory (`winEncounter`). Unassigned triggers go in a final Unassigned lane.

---

## 3. Objective assignment

Each trigger gets exactly one objective (or Unassigned), a confidence level, and a reason string. Run these passes in order. Later passes only assign triggers that earlier passes left unassigned.

### Pass 1: Explicit override (`explicit`)

If the trigger has an `objective` field in the editor's trigger data, use it. Reason: "set explicitly in map data."

### Pass 2: Objective-text and target match (`explicit`)

Match each trigger's `setObjectiveText` text, if any, against the text of each objective. An exact or near-exact match assigns the trigger to that objective. Reason: "sets this objective's text."

### Pass 3: Anchors and closers (`explicit`)

For each objective, use its `kind` and `params` to find anchor and closer triggers:

- `defeat_group` (group G): anchor = a trigger that produces `group:G`. Closer = a trigger consuming `group:G` through `groupDefeated`.
- `defeat_boss` / enemy-targeted: find the group containing the enemy in `spawns.enemies`, then treat as `defeat_group`.
- `collect_keys` (var V, count n, type T): anchors = triggers producing `var:V`. Closer = trigger consuming `var:V` through `variableAbove` at threshold n-1.
- `search_shelves` (count n): anchors = triggers on interactables of type Shelf that produce a counter var. Closer = trigger consuming that counter with `variableAbove` threshold n-1.
- `read_lectern` (interactable I): anchors = triggers on `int:I` with `interacted` or `choiceMade`. Closer = the trigger that completes the puzzle (section 5), or any trigger that consumes the objective's completion key.

Reason: "anchors objective X" or "closes objective X."

### Pass 4: Phase gates (`explicit`)

A trigger with a `varEquals` condition on a variable that is the phase variable of an objective belongs to that objective. Determine phase variables from `goToObjective` and `setVariable` on completion triggers. Reason: "gated by <var> == <value>."

### Pass 5: Propagation (`inferred`)

For each unassigned trigger, collect the objectives of the producers of its consumed keys. Ignore keys that are phase variables (already handled in Pass 4), since they would pull everything into one lane.

- One objective found: assign it, `inferred`.
- Several objectives found: assign the latest in lane order, `shared`.
- None: leave unassigned for now.

Repeat this pass until no trigger changes.

### Pass 6: Leftovers

- `mapStart` triggers with no objective: Setup lane, `inferred`, reason "runs at map start."
- `winEncounter` triggers: Victory lane.
- Everything else: Unassigned, `unassigned`, reason "no link to an objective found."

### Confidence display

- `explicit`: no badge.
- `inferred`: faded badge.
- `shared`: warning badge, and show the other candidate objectives in the card's tooltip.
- `unassigned`: red badge.

---

## 4. Phase variable detection

Do not hard-code `quest_step`. Detect phase variables by behavior.

A variable is a phase candidate when:

- It is set by `setVariable` to literal integers, and those values form a short sequence (2 or more distinct values, usually 1 to 5).
- It gates other triggers through `varEquals` (at least 2 gates).
- It is set in the same trigger as a completion event (`groupDefeated`, `variableAbove`, `variableEquals`) or alongside `goToObjective`, `setObjectiveText`, or `unlockDoor`.

Score candidates by: distinct values, gate count, completion-trigger sets, objective-text sets, and monotonic increase. A name hint (`quest`, `phase`, `stage`, `step`) adds a small bonus only. Accept the top candidate above a threshold. If none qualifies, the map has no phase variable, and Pass 4 is skipped.

Report the decision in the UI: "Phase variable: `<name>` (N values, M gates)."

Maps may have more than one phase variable (for example chapter and step). If so, treat the second as a sub-phase inside the first.

---

## 5. Puzzle clusters

Puzzles are a distinct structure. Detect them and display them as a collapsible cluster.

### 5.1 Detection

A puzzle cluster exists when all of these hold:

1. A `showChoice` action (or a `choiceMade` event) is on one interactable, call it the **control interactable**.
2. There are `choiceMade` triggers on that interactable, one per option, and they set one or more **puzzle variables** (vars that are 0 at `mapStart` and set to small values).
3. A **submit** trigger (typically `interacted` on the control interactable, or `variableEquals`) gates on the puzzle variables with `varEquals` or `varNotEquals`, and produces a **solved** variable or completes an objective.

Failed submits are triggers with `varNotEquals` or incomplete-state gates that produce a message or a counter (for example `wrong_cases`). These are **branches** off the submit node.

### 5.2 Cluster contents

Inside the cluster, show:

- The control interactable as a header card, listing all its triggers in a sub-list (not one card per trigger).
- Each puzzle variable as a small node, labeled with its value range.
- The submit node, with its gate conditions listed.
- Wrong-answer and "too early" branches as dashed outgoing edges labeled with their condition.
- The solved output edge, which connects to the objective the cluster closes.

### 5.3 Assignment

The whole cluster belongs to the objective it closes. Each trigger inside it gets `cluster: <id>` and the same objective. Reason: "part of puzzle on <interactable name>."

---

## 6. Display

### 6.1 Layout

- Lanes as vertical columns, left to right, per section 2.3.
- Inside each lane, cards stack top to bottom in execution order (phase-gated and anchor triggers first, then propagated triggers).
- Each objective is a rounded frame. Header: objective text from `objectives.primary` or `optional`, and the objective kind as a small label.
- Puzzle clusters are nested frames inside their objective frame, collapsed by default to a single header card showing the number of triggers.

### 6.2 Edges

- Solid: `var:` keys.
- Dashed: `group:` keys (spawn and reveal).
- Dotted: `int:` keys (interactable state changes).
- Bold: `obj:` keys (explicit objective transitions).
- Dash-dot: `choice:` keys.

Edge labels show the key name on hover, not always.

### 6.3 Interaction

- Click an objective frame: highlight it and dim others.
- Click a trigger card: show a side panel with the trigger as the editor holds it, plus `reason`, `confidence`, `consumes`, and `produces`.
- Click a confidence badge: show the candidate objectives and why each was or wasn't chosen.
- Double-click a card: open the trigger in the map editor (keep the existing editor hook).

### 6.4 Summary bar

At the top of the chart, show:

- Map name and author.
- Phase variable detected (or "none").
- Counts: explicit, inferred, shared, unassigned.
- A "show unassigned" toggle.

---

## 7. Test plan

Verify against both reference maps. Compare to the expected results below. Do not mark the upgrade complete until both pass.

### 7.1 Reference map A: "THE FIRST SPARK OF SHADOW SICKNESS"

- Phase variable: `quest_step` (values 1, 2, 3; gates on most triggers).
- Expected objectives: 3 primary (defeat group R1C2, collect 3 shadow vessels, defeat Mistwitch), 1 optional (search shelves, count 3).
- Expected lanes: Setup, Obj 1, Obj 2, Obj 3, Optional, Victory.
- Expected Setup: `trigger_var_loot_init`, `trigger_optional_reward_init`, `trigger_obj_start`.
- Expected Obj 1 anchor: `sight_0_20_5`. Closer: `trigger_obj_step_1_done`.
- Expected Obj 2 closer: `trigger_var_loot_complete_step2`.
- Expected Obj 3 anchor: `sight_0_7_10`. Closer: `trigger_win`.
- Expected choice cluster under Obj 1: `trigger_choice_step1_prompt`, A and B branches, marked as a puzzle-style choice (not a dial puzzle).
- Expected `trigger_test_step*` and `trigger_message_step*` (fire on `objectiveComplete`): Unassigned or Inferred, with reason "event `objectiveComplete` has no producer in this map." Flag these as an open question in the UI.

### 7.2 Reference map B: "THE UNSEALED LETTER"

- Phase variable: detect from `goToObjective` transitions. Expect no `quest_step`-style variable; Pass 4 may find none.
- Expected objectives, in order: collect 3 waybills (`loot_progress_step1`), search 2 shelves, read lectern (interactable 5), defeat group P2. Plus optional search 3 shelves.
- Expected Obj 1 closer: `trigger_var_loot_complete_step1`.
- Expected Obj 2 closer: `trigger_obj_step_2_done`.
- Expected Obj 3 (read lectern): puzzle cluster on interactable 5, containing `trig_entry_open_*`, `trig_entry_pick_*_0..2`, `trig_entry_try_*`, `trig_entry_submit`, `trig_case_*`, `trig_case_incomplete_*`, `trig_alarm`. Solved output sets `entry_ready`, which closes via `trigger_obj_step_3_done`.
- Expected Obj 4 (defeat group P2): anchor `trig_entry_submit` branch or `trigger_obj_step_3_done` (revealTiles/spawnGroup for P2). Closer: `trigger_win`.
- Expected optional lane: `trig_opt_reward_0_shelf_6`, `_15`, `_16`, closer `trig_opt_reward_0_done`.
- Expected Unassigned: `trig_intro_tour` and `trigger_guided_tour` (presentation only). Mark as Setup if the user prefers, but default is Unassigned with reason "presentation-only, no objective link."
- `trig_finale_forced_early` (doorOpened on interactable 1): should show as a branch off the puzzle cluster, labeled "forced early".

### 7.3 Generic tests

- Load a map with no objectives. Chart must fall back to connected components without error.
- Load a map with a trigger that has an unknown action kind. It must show as "unrecognized" and not crash.
- Load a map with two phase candidates. The summary bar must report both.
- Change a gate value for a trigger through the editor. The chart must recompute and move that trigger to the correct lane without a reload.

---

## 8. Implementation order for the agent

1. Add or confirm the read-only accessor to the editor's map data (section 1). Build the normalized model (section 1). Unit test that every reference map loads without errors.
2. Build the key producer/consumer index and edge builder (section 1.3). Verify edge counts on map A against a hand count of `quest_step` gates.
3. Implement objective normalization and lane ordering (section 2).
4. Implement Passes 1 to 6 (section 3). Add reason strings from the start, not later.
5. Implement phase detection (section 4). Report its decision.
6. Implement puzzle detection and clusters (section 5).
7. Update the display layer (section 6): lanes, frames, edge styles, side panel, summary bar.
8. Run the full test plan (section 7). Record any mismatch and fix the rule that caused it, not the expected result.

---

## 9. Open questions

Decide these before or during implementation. Record the decision in a comment at the top of the assignment module.

1. **`objectiveComplete` event.** Triggers listening for it (`trigger_test_step*`, `trigger_message_step*`, `trigger_win`) may not fire if the engine does not emit it per objective. Confirm with the engine. Until then, show them with a warning badge.
2. **`read_lectern` completion path.** The objective may complete through `trigger_win` (`objectiveIs`) or through the submit branch setting `entry_ready`. The chart should show the actual path. Confirm which path the engine uses.
3. **Presentation triggers.** Guided tour and intro triggers have no objective link. Decide whether to show them in Setup or Unassigned by default.
4. **Timer tests.** `trigger_test_step4` on `everyNRounds` gated only by phase may fire before the objective is reachable. Flag it as a timing risk rather than correcting it.

---

## 10. Definition of done

- Both reference maps load and produce the expected lanes, anchors, and closers in section 7.
- Every trigger has an objective (or Unassigned), a confidence level, and a reason string.
- The puzzle cluster on map B is collapsible and shows wrong-answer branches.
- The summary bar reports the phase variable decision and counts.
- Unknown event or action kinds do not crash the chart.
- The chart recomputes correctly when the source map is edited.
