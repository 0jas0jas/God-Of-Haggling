# God of Haggling: Claude Code project guide

COMP 361 (McGill), Theme #2: a Unity game loosely based on Dungeons & Dragons.
Team: Ojas (lead, UI), Arnold (haggling system and design), Max (AI dialogue, saving).

## What the game is

A comedy Facebook Marketplace game. The player haggles with sellers to buy items for a friend.
Each haggle is a turn-based "battle": both sides have a **Resolve** bar (like HP), pick one of
five D&D-style **virtues** each round, and roll a d20. When a side's Resolve reaches 0, it concedes.
An LLM writes the seller's chat lines for humour, but **it never decides anything**.

## Current goal: iteration 1 ("one playable haggle")

Build the smallest version that plays from start to finish:

- one seller, one item, one haggle
- the full v1.1 rules below (counters, d20, damage, greed, conceding, blocking)
- a plain UI: virtue buttons, an ask field, two Resolve bars, a round log, a result screen
- canned seller lines from a JSON file (no live LLM yet)

**Not in iteration 1. Do not build these yet:** the marketplace feed, multiple sellers,
saving/loading, the score screen, the card hand and items (v1.2), the LLM relay server,
macOS/Linux builds, real art. Use placeholder shapes and default fonts.

## Rules that matter more than anything else

1. **The haggle engine is plain C#, not MonoBehaviour.** It lives in its own assembly
   with no `UnityEngine` dependency except where unavoidable, so it can be unit-tested
   and reused. The UI only calls into it and displays results.
2. **Randomness is injected.** The engine takes an `IRandom` (or `System.Random` with a seed),
   so tests can force rolls like a natural 20.
3. **Sellers, items and difficulty are data, not code.** Use ScriptableObjects. Adding a seller
   must never require new code.
4. **The dialogue layer only narrates.** `IDialogueService` receives the round result and the
   seller's personality and returns text. It cannot change prices, damage or outcomes.
   If dialogue fails or is slow, the game falls back to canned lines and keeps going.
5. **Every number below is a tunable setting**, kept in one config object, not scattered
   magic numbers.

## Haggle rules (v1.1, agreed by the team)

### Virtues and counter chart

Virtues: Deception, Intimidation, Insight, Charisma, Persuasion.
Rows are the player's pick, columns the seller's pick. W = row side gets the counter bonus,
L = column side gets it, · = neutral.

| You ↓ / Seller → | Deception | Intimidation | Insight | Charisma | Persuasion |
|---|---|---|---|---|---|
| Deception | · | W | L | W | · |
| Intimidation | L | · | W | W | · |
| Insight | W | L | · | W | · |
| Charisma | L | L | L | · | W |
| Persuasion | · | · | · | L | · |

The chart is symmetric in the sense that if A beats B, B loses to A. Store it as data and
write a test that checks this.

### One round

1. Player picks a virtue and their current ask, then locks in.
2. Seller picks a virtue (see "Seller AI").
3. Both roll a d20.
4. `score = d20 + stat for that virtue (0–5) + 5 if that virtue counters the other's`
5. `gap = |playerScore − sellerScore|`. A tie deals no damage.
6. `greed = |listingPrice − ask| / listingPrice` (listing $100, asking $70 → 0.3)
   - player wins the round: seller loses `gap × 4 × (1 − greed)`
   - seller wins the round: player loses `gap × 4 × (1 + greed)`
   - a winning Charisma pick deals ×1.5
   - natural 20: that side wins the round automatically, ×2 damage
   - natural 1: that side loses the round automatically
   - if both roll a natural 20 or both roll a natural 1, treat it as a normal score comparison
7. Check for concession.

**Ask rule:** when buying, the player's ask can only go **up** between rounds
(when selling, only down). The engine rejects an invalid ask.

### Starting values

- Player Resolve: 100. Player virtue stats: 0–5 each, set in a config asset.
- Seller Resolve and stats come from the seller's personality asset.

### How a haggle ends

| Event | Result | Points (for later) |
|---|---|---|
| Seller Resolve hits 0 | Deal at the player's current ask | + (listing − final price) |
| Player Resolve hits 0 | Player chooses: pay the listing price or walk away | 0 if pay, small loss if walk |
| Opening ask's discount is larger than the seller's `insultThreshold` | **Blocked**, haggle over immediately | Big loss (e.g. −500) |

The engine returns one of: `Continue`, `SellerConceded`, `PlayerConceded`, `Blocked`.

### Seller AI

Each seller personality has:

- `resolve` (starting HP)
- `stats` for the five virtues (0–5)
- `insultThreshold` (largest discount allowed before blocking, e.g. 0.5)
- `predictability` (0–1)

Pick rule: with probability `predictability`, pick a virtue that counters the player's
most-played virtue so far (if several do, take the one with the highest seller stat).
Otherwise, pick randomly with each virtue's weight = `1 + stat`.

### Difficulty tiers (LevelConfig)

| Tier | Resolve | Total stat points | Predictability | Insult threshold |
|---|---|---|---|---|
| 1 (easy) | 60 | 8 | 0 | 0.6 |
| 2 | 100 | 12 | 0.25 | 0.45 |
| 3 (hard) | 140 | 16 | 0.5 | 0.3 |

Iteration 1 only needs one tier-1 seller, but build the asset so tiers 2 and 3 are just new data.

## Architecture (from our A3 domain model)

| Area | Classes |
|---|---|
| Haggling (pure C#) | `HaggleSession`, `NegotiationEngine`, `DiceRoller`, `OfferResult`, `CounterChart`, `SellerAI` |
| Data (ScriptableObjects) | `SellerPersonality`, `ItemData`, `LevelConfig`, `HaggleTuning` |
| Dialogue | `IDialogueService`, `FallbackDialogue` (reads `dialogue.json`), `DialogueContext` |
| Unity side | `GameManager` (entry point), `HaggleScreen` (UI), `UIManager` |

`HaggleSession` holds the current ask, both Resolve values, round history and state.
`NegotiationEngine.Resolve(...)` takes both picks, both rolls and the ask, and returns an
`OfferResult` (scores, winner, damage, flags like nat 20, and the end state).

Suggested folders:

```
Assets/
  _Project/
    Scripts/
      Core/        # pure C# engine, own .asmdef
      Dialogue/
      Game/        # MonoBehaviours, UI
    Data/          # ScriptableObject assets: sellers, items, tuning
    Scenes/        # Haggle.unity for iteration 1
    StreamingAssets/dialogue.json
  Tests/
    EditMode/      # tests for Core, own .asmdef
```

## How to work

- First, check the Unity version in `ProjectSettings/ProjectVersion.txt` and match it.
  Don't upgrade packages or the editor without asking.
- Work in small steps. After each step, make sure the project compiles and the EditMode tests
  pass, then stop and summarise what changed so the human can open Unity and check.
- Write EditMode tests (Unity Test Framework / NUnit) for every rule above before or alongside
  the code. Use seeded or fake randomness.
- **Verify with the Unity CLI, not by asking the human to press Play.** See "Unity from the
  command line" below. Run the EditMode tests after every change to `Core/`, and read the
  results file before saying a step is done.
- Don't create or edit `.meta` files, scenes or prefabs by hand beyond what's needed.
  When a step needs clicking in the Unity editor (making an asset, wiring a button),
  tell the human exactly what to click instead of guessing at YAML.
- Use git: one branch per milestone, small commits with clear messages. Make sure a Unity
  `.gitignore` exists (Library/, Temp/, Obj/, Build/, Logs/, UserSettings/).
- Target platform is Windows 10/11 first.
- If a rule here is unclear or two rules conflict, ask instead of inventing one.

## Unity from the command line

The editor is at (Windows, installed through Unity Hub):

```
"C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe"
```

Use the version from `ProjectSettings/ProjectVersion.txt`. If that path doesn't exist, ask the
human where Unity is installed. Store it once in a small script (e.g. `tools/unity.ps1`) so
every command uses the same path.

**Run the EditMode tests** (also checks that everything compiles):

```
Unity.exe -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults/editmode.xml -logFile TestResults/editmode.log
```

- Don't add `-quit` with `-runTests`, because Unity exits by itself when the tests finish.
- Exit code 0 means everything passed. Otherwise read `editmode.xml` for failed tests and
  `editmode.log` for compile errors (search for `error CS`).

**Just check it compiles:**

```
Unity.exe -batchmode -nographics -quit -projectPath . -logFile TestResults/compile.log
```

**Make a Windows build** (only from milestone 4 on, once a scene exists): add a static
`BuildScript.BuildWindows()` in an `Editor/` folder that calls `BuildPipeline.BuildPlayer`
for `StandaloneWindows64` into `Build/Windows/`, then run:

```
Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod BuildScript.BuildWindows -logFile TestResults/build.log
```

Notes:
- Batch mode fails if the project is open in the Unity editor. If the log says the project is
  locked, ask the human to close the editor, then run it again.
- The first run imports the whole project and can take several minutes. Allow for that.
- Add `TestResults/` and `Build/` to `.gitignore`.

### Linux dev machine (Ojas): use the Unity CLI instead

On Linux the `unity` CLI (`~/.local/bin/unity`) drives the open Editor through the
`com.unity.pipeline` package, so the Editor can stay open:

```
unity status                                          # Editor should be "ready"
unity command script recompile                        # then poll: unity command script recompile_status
unity command test run --mode editor                  # EditMode tests in the open Editor
unity command console get --level error               # compile/runtime errors
```

The Windows batch-mode commands above remain the reference for Windows teammates and CI.

## Iteration 1 milestones

1. **Skeleton:** folders, `.asmdef` files for Core and Tests, `.gitignore`, an empty Haggle scene.
2. **Engine:** `CounterChart`, `DiceRoller`, `NegotiationEngine`, `HaggleSession`, `SellerAI`
   with full EditMode tests (counters, score, greed, damage, Charisma ×1.5, nat 20/nat 1,
   ask rule, blocking, both concession paths, seller pick weights and predictability).
3. **Data:** ScriptableObjects for `SellerPersonality`, `ItemData`, `LevelConfig`, `HaggleTuning`,
   plus one sample seller and one sample item.
4. **Playable screen:** five virtue buttons, an ask input, "Lock in" button, two Resolve bars,
   a scrolling round log showing both rolls and the damage, and a result panel
   (deal / pay or walk / blocked). Placeholder visuals only.
5. **Dialogue stub:** `IDialogueService` and `FallbackDialogue` that picks a canned line from
   `dialogue.json` by outcome (e.g. seller won round, seller lost round, blocked, conceded).
   The chat text appears in the round log. No network calls.

Iteration 1 is done when someone can press Play, haggle with one seller, and reach every end
state (deal, pay/walk, blocked), with all tests green.

## Later iterations (for context only, don't build)

- Iteration 2: live LLM dialogue through a small relay server (the API key stays on the relay,
  5-second timeout, falls back to `dialogue.json`), marketplace feed with several sellers,
  scoring.
- Iteration 3: v1.2 card hand and items, saving to `save.json`, more tiers, art, then
  macOS/Linux builds.
