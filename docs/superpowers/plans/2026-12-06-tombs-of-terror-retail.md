# Retail Tombs of Terror (Normal and Heroic) on the client's own screens (step 6) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. The owner's lean rules apply: one agent per
> chunk (six chunks below), narrow checks while working, no per-task review; full suites, one review and one fix batch at
> the end (Task 19). Chunks 1-5 run now. **Chunk 6 waits for the owner's answers to the open questions (Q1, Q3 Heroic
> part, Q4, Q6, Q7, Q8, Q9, Q14, Q15) and runs only after they arrive.** Task 19 runs after chunk 6. Steps use checkbox
> (`- [ ]`) syntax for tracking.

**Goal:** The owner opens Tombs of Terror (AdventureDbId 513, ULDUM) from the client's Solo Adventures screen in Normal
(mode 5) or Heroic (mode 7) and plays it as retail. The run goes:
- an explorer first, then a signature treasure, then a Hero Power and a deck from the client's own loadout, each with its
  retail unlock counter, and the Jr/Sr upgrade;
- one of four chapters, with an optional anomaly;
- eight real local matches against bosses drawn from the chapter's level pools, with per-level retail decks (Heroic: the
  Heroic lists and px Hero Powers);
- a Plague Lord last, whose Health persists between runs and whose phases change its deck and power;
- Bazaar Bob's tavern as a real Friendly Encounter after rounds 3 and 5; bundles, passives and treasures on the retail
  cadence; a tie retried;
- Chapter V as one match against Tekahn with the four explorers in relay;
- crowns per chapter, owed packs and the two card backs.

Run and progress survive a restart. Dungeon Run, Monster Hunt, Rumble Run, the Dalaran Heist and the combined mode
(borrowing Blackrock Crash 574) do not change behaviour. Every value no source settles stays a marked data field. A run
that needs one stops with that question's number; nothing is guessed.

**Architecture:**
- **Retail layer.** The retail layer that the four earlier adventures built is generalised only where Tombs needs it:
  `plugin/DungeonRun/Retail/*`, `RetailAdventureRuntime`, `NativeAdventureDriver`, `NativeAdventureChooser` and
  `LocalProfile.GrantAdventureCardBack`. It gains:
  - dual-class explorers with signature-treasure loadouts;
  - a Plague Lord block (persistent Health, phases);
  - a finale block (hero relay);
  - per-level decks with phase lists and the "one level below" cut;
  - a wider tavern table (costs up to 4, Gold per visit, VIP, House Special);
  - `"open": "Qn"` markers.

  Every new data key and saved member is optional and defaults to today's behaviour.
- **Data.** `data/retail-adventures/uld-v1.json` carries both modes. Boss decks are derived per run seed, round, mode and
  phase by a pure builder. Offers, tavern visits and the anomaly are drawn once and stored.
- **Engine work.** All of it is new content or default-off plan fields, so nothing changes for existing cards or plans:
  - the 38 Heroic px powers;
  - the retail Plague Lord phase rules;
  - the retail finale relay (a player choice, draw to a full hand, the Soul Pyre loss);
  - the ULD tavern cards and their run edits;
  - six new run counters.

  Retail-only admission goes through `uld-v1.json` lifts. `encounters-v1.json`, `DungeonRunAdmission` and the combined
  data stay unchanged.

**Tech Stack:**
- C#: the net48 plugin (LangVersion latest), and the net10 verify suites and tests.
- Harmony patches by reflection.
- The SabberStoneCore engine.
- XmlSerializer sidecar saves and JSON data.

**Spec:** `docs/superpowers/specs/2026-12-04-retail-solo-adventures-design.md`. The parts this plan implements are sections
2, 3 and 5.1-5.5, the "Tombs of Terror" row and the content rules of section 6, section 7, and order-of-work step 6.

Binding inputs, in this order:
1. The owner's rulings `$S/uld/uld-owner-rulings.md` (2026-12-06), cited "Qn". Accepted: Q2, Q3 (sourced part), Q5, Q10,
   Q11, Q12, Q13, and card backs 178/179 by convention. Open: Q1, Q3 (Heroic part), Q4, Q6, Q7, Q8, Q9, Q14, Q15.
2. The spec.
3. The research `$S/uld/uld-research.md`, cited "research §N". Its engine work is cited "E1"-"E11", its detail files by
   name.

Model and reused work:
- `docs/superpowers/plans/2026-12-06-dalaran-heist-retail.md` ("DAL plan") and HANDOFF.md 3.7 and 3.9-3.11.
- The Heist rulings `$S/dal/dal-owner-rulings.md`, cited "DAL Qn / On" where a general ruling carries over, as the
  research brief lists.
- The LOOT, GIL, TRL and DAL client maps stay binding. Task 13 writes the ULD map
  `docs/superpowers/specs/2026-12-06-tombs-of-terror-retail-client-map.md` ("ULD map §X").

## Global Constraints

### Paths, logs and branch
- Shorthand:
  - `S=/tmp/claude-0/-home-user-SoloStone-wip/17cd0c92-5ca0-5f23-99aa-03b6556206e0/scratchpad`.
  - `W=` the execution worktree, on branch `feat/retail-tombs` from `wip/retail-uld` (this plan's commit).
  - `hrun <cmd>` means `HRUN_WAIT=86400 bash $S/hrun.sh <cmd>`. Every build and test runs through it.
- Logs go to `$S/uld/*.log` and are read only on failure.
- Never push from a chunk; Task 19 pushes.

### Retail values and the open questions
- Owner's rule: copy retail's final patched state. Never invent a rule, pool, deck, value or reward.
- Every data value names its source: a wiki page, a Blizzard or HSTD article, a client row, `owner 2026-12-06 Qn`, or
  `owner DAL Qn/On` for a carried-over general ruling.
- **Open questions are data, never code constants.** Each open value is a value object `{ "open": "Qn", "question":
  "<one line>", "value": null }` (a switch: `"value": null` with the allowed values listed). The parser collects them
  into `RetailAdventureData.Open` (data path -> question id).
  - A run step that needs an open value stops with `RetailRun.Blocked(s)` = that id. The run is kept and the driver
    refuses Play with a log line naming the question. Spec 5.2: missing values block release until the owner rules.
  - Tests read each such value from the data file. While it is open they assert the block; once filled, they assert the
    data's value. No test, harness or task picks a stand-in value.
  - A task that finds a further unsourced value stops and adds it to the "Open" list. It never fills one in.
- SoloStone rules carry `"flag": "soloStone"`: the card backs 178/179 (by convention, as Heist Q10). Readings the plan has
  to make carry `"provisional"` entries and appear in "Open" (R1-R11).

### Behaviour the other adventures keep
- Dungeon Run, Monster Hunt, Rumble Run and the Heist do not change:
  - `loot-v1.json`, `gil-v1.json`, `trl-v1.json` and `dal-v1.json` stay untouched;
  - `bash verify/bin/same.sh only adv/c-retail-loot adv/c-retail-gil adv/c-retail-trl adv/c-retail-dal` gives 0 differing
    lines against a base run;
  - their saves write the same XML bytes: every new `RetailRunState` / `RetailProgress` member has `ShouldSerialize*`
    false at its default.
- The combined mode does not change:
  - `data/dungeon-run/*.json` stays as it is: `encounters-v1.json` keeps its 77 ULDA rows, the substituted decks and the
    relay rows, and `tavern-v1.json` is kept;
  - `DungeonRunAdmission*`, `NativeDungeonRunPicker` (Blackrock Crash 574, keys 389/390) and `tests/goldens` stay as they
    are;
  - every new engine plan field defaults to today's behaviour: forms, relay order, `RelayDraw` 4 and `TurnCap` 100 stay
    as they are for every existing plan.
- **No re-recording (owner O4).** A verify, golden or baseline line that moves only because this branch scripted a new
  card goes on the moved-lines list (Open O4), never re-recorded. The new suite's baseline (c-retail-uld) is recorded
  only with the owner's yes.

### Tombs values pinned by the rulings and research
Each is a data value with its source.

**Identity** (research §7, client):
- Normal: AdventureData 1197, mode 5, keys `ADVENTURE_DATA_SERVER_ULDUM` 318 / `ADVENTURE_DATA_CLIENT_ULDUM` 90, boss card
  back 178.
- Heroic: AdventureData 1248, mode 7, keys `ADVENTURE_DATA_SERVER_ULDUM_HEROIC` 380 / `_CLIENT_ULDUM_HEROIC` 379, boss
  card back 179.
- `adventure` "ULDUM" (AdventureDbId 513), ADVENTURE 513, prefab `Card_DungeonCrawl_Boss_ULD`.

**Explorers** (research §1, §3): hero cards `ULDA_Reno`, `ULDA_Finley`, `ULDA_Elise` and `ULDA_Brann`. All are open from
the start (every chapter owned, spec 7; `ignoreHeroUnlockRequirement` 1).

| Explorer | Guest hero | Classes | BOSS_WINS subkey | RUN_WINS subkey |
|---|---|---|---|---|
| Reno | 81 | Mage / Rogue | 98 | 99 |
| Finley | 82 | Paladin / Shaman | 82 | 83 |
| Elise | 83 | Druid / Priest | 86 | 87 |
| Brann | 84 | Hunter / Warrior | 96 | 97 |

**Decks** (research §3):
- Four per explorer: the research §3 table's ids and cards, one copy each.
- Sort 0 is free. Sorts 1, 2 and 3 open at 8, 16 and 24 on the explorer's BOSS_WINS subkey, per mode.
- Sort 3 is the Random deck: ULDA_900-903, decks 2614-2617; its composition is **Q6**.

**Hero Powers:**
- `ULDA_<Explorer>_HP1` is free.
- HP2 and HP3 open on subkeys 314-321 at the research §3 values: Elise 100 / 100, Brann 300 / 50, Reno 30 / 250,
  Finley 50 / 50.

**Signature treasures** (research §3; ADVENTURE_LOADOUT_TREASURES 1-27):
- Six per explorer, unlocked as follows:
  - free;
  - BOSS_WINS 5;
  - Plague Lord damage 50 (subkeys 487 Reno, 488 Elise, 486 Brann, 489 Finley);
  - RUN_WINS 1 (the Jr card), 2 and 3.
- Jr -> Sr at 4 different Plague Lords defeated: subkeys 491 Reno (ULDA_016 -> 021), 492 Elise (017 -> 022), 490 Brann
  (018 -> 023) and 493 Finley (015 -> 020).
- Normal and Heroic keep separate unlocks.
- Start-of-run order: explorer, signature treasure, then the Hero Power and deck in DAL's order (research §3,
  recommendation accepted).

**Chapters** (research §1, client WING and SCENARIO):

| Chapter | Wing | Twist | Normal / Heroic scenario | Final boss |
|---|---|---|---|---|
| I | 1992 | ULDA_801 | 3428 / 3433 | `ulda_39_vesh` |
| II | 2246 | ULDA_802 | 3429 / 3434 | `ulda_38_kzrath` |
| III | 2247 | ULDA_804 | 3430 / 3435 | `ulda_37_xatma` |
| IV | 2248 | ULDA_803 | 3431 / 3436 | `ulda_40_icarax` |
| V | 2249 | ULDA_801 (Open R4) | 3432 / 3437 | `ulda_67_tekahn` |

- Chapters I-IV have 8 rounds and Chapter V has 1.
- Level pools come from the W Template copy `$S/uld/w/tmpl.txt`, mapped to encounter ids by `$S/uld/urls.txt`. A "gold"
  entry is the same encounter, one form per boss (DAL Q5 carried over). Pool sizes:
  - Chapters I and II: 3, 4, 5, 5, 5, 5, 5, 1;
  - Chapter III: 3, 4, 5, 5, 4, 4, 5, 1, with Jythiros `ulda_58_jythiros` held out of levels 5 and 6 (**Q14**);
  - Chapter IV: 3, 4, 5, 5, 5, 5, 6, 1;
  - Chapter V: 1.
- That gives 77 bosses with a `levelDecks` entry (Tekahn included) and Jythiros held.

**Health and Mana:**
- Player Health 15, +5 per win, up to 50 at boss 8 (Q2).
- In Chapter V each explorer has 50 Health, 200 in all (W Tekahn; ULDA_Explorers).
- Regular boss Health per level and mode is **Q1**.
- Plague Lords:
  - Normal start 300 (Q3, W).
  - Heroic start is **Q3**.
  - Stored per chapter (subkey 439 per wing). Stored per mode or shared is **Q3**, a switch.
  - After a loss, the Health left becomes the new maximum (W).
  - Back to 300 once beaten (HSTD).
- Tekahn: 300, never persistent (W).
- Phases: 201-300 is phase 1, 101-200 phase 2, 100 or less phase 3 (Q12). Each phase caps the maximum Health at 300 / 200
  / 100.
- Boss Mana bonus 0 in every round (research §1: no source names one; recommendation accepted).
- The player always goes first and nobody gets The Coin (W).
- Plague Lord and Tekahn fights have no turn limit (W).

**Boss decks** (research §2, `$S/uld/wiki-resolved.json`):
- The mode's retail list, played whole (Q5, DAL O11 carried over).
- A list the wiki notes as "for level N" loses 5 random cards when met at level N-1 (W notes, per boss).
- Pool bosses draw their level's "Total cards" (Terraviss 15; 20, Heroic 15 at both levels). The size and copy rule of
  Skarik, Water-Toting Murlocs and Gorebite are **Q4**.
- Heroic uses the Heroic list and the px power where one exists (38: `$S/uld/wiki-decks.txt`).

**Plague Lord phases** (research §1, §2, W Plague_Lords):
- At a threshold the deck is replaced by the phase list, the phase's power and hero enter, and the phase's extras are
  drawn: Vesh 5, the others 3 (the list entries `extra: true`).
- Nothing extra when a fight starts in phase 2 or 3.
- A "set Health" effect (Flex-plosion) keeps the phase until the boss is next damaged.
- Vesh keeps Surprise! Murlocs!.
- Corrupted Blood drawn before the swap puts its 2 copies into the new deck.

**Tekahn** (W Tekahn, HSTD):
- 40-card phase lists in each mode.
- At each phase change he draws until his hand holds 9.
- The relay:
  - the player chooses an explorer and one of its unlocked powers;
  - that explorer's unlocked signature treasures are shuffled into its deck: deck 1 always (Q13; Reno's is 2572);
  - when an explorer dies, at the start of the player's next turn they choose a remaining one; the deck is replaced and
    they draw to a full hand;
  - a Soul Pyre death while explorers remain is a loss.
- Heroic phase 1 and 2 powers are **Q15**; phase 3 is `ULDA_BOSS_67p3` in both modes.

**Picks** (research §4):
- Bundles after every round but the last; the pools and draw are **Q9**.
- Passives after rounds 1 and 5: 30 (pools.txt; ULDA_011 VIP included).
- Treasures after rounds 3 and 7: 28 (pools.txt).
- Offers are three distinct and unowned (DAL Q11 carried over).

**Tavern** (research §4):
- A real match after the picks of rounds 3 and 5: host `ULDA_BOSS_99h`, 40 Health; scenarios 3438 / 3439.
- Gold 2 at the first visit and 3 at the second.
- Boards 4 / 4.
- The 23 cards and costs of research §4: the 14 returning cards (DALA_902-910, 912-914 with ULDA_911 Kindle and ULDA_912
  Recruit) and the 9 new ones (ULDA_601-606, 608, 038, 019).
- VIP Membership (ULDA_011): boards 7 / 7, hand 9, plus Tea Time ULDA_504, Upgraded Pack Mule ULDA_024 and House Special
  ULDA_607.
- **Q7** covers: the cards dealt, the VIP Gold (6 or 7), Bob's minion pool, which player minions are placed, and what
  ends a visit.
- House Special: the four Bombastic Decks of `$S/uld/w/r_House_Special.txt`, keeping Twist and Passive cards. The choice
  between them is **Q8**.

**Hearthstone (ULDA_111)** (F37444, DC): it escapes to the tavern, the card leaves the deck, and the next fight is a new
boss of the same level. It is never in the finale deck (W Tekahn).

**Tie and loss:**
- Tie: retry the same boss, Health and deck list, reshuffled (W "try the round again"; DAL Q3 reshuffle carried over).
- A loss or a concede ends the run.
- A stored run that no longer builds is trashed.

**Anomaly** (Q10, research §4): uniform over the 17 of research §4, the client default ULDA_713 (card 58856), rolled
at chapter select when the toggle is on and kept for the run; both modes; none in Chapter V; open from the start.

**Gates:**
- Heroic chapter N opens after chapter N is completed in Normal (client 1248).
- Chapter V opens after Chapters I-IV are completed, per mode (Q11).
- "Completed" is reading R1.

**Rewards:**
- 3 Saviors of Uldum packs per chapter, owed and never opened (W, HSTD; when they are owed is R2).
- 1 Golden Classic pack when all five chapters are completed in Normal (W).
- Card back 178 "Titanic Tasks" for all five in Normal and 179 "Tomb Invader" for all five in Heroic (BN; ids by
  convention, flag).
- Crowns per explorer per chapter per mode (`DisplayHeroWinsPerChapter`).
- Missions: Normal 395 and 405-408 (reqProgress 1, grant 2); Heroic 409-413 (2 / 3).

**Counters** (research §6; DAL O2 carried over, R11): the run player's side only, every boss fight whatever its outcome,
ties included, never in the tavern, Normal and Heroic apart.

### Code and client rules
- Never write the client's retail save data. ULD keys 318/90 and 380/379 are answered only in the client's memory cache,
  and only while a driver session for that mode is on its path. They are cleared when it ends and mirrored into
  `retail-adventures.xml`.
- `plugin/DungeonRun/**` references no client, Unity, `LocalProfile` or `LocalCardCatalog` type.
- Client-facing code compiles against the owner's references and passes `bash $S/dr/plugin-check.sh $W`: 0 errors,
  Installer warnings at the branch base's count (76), Mono guard PASS.
- Every client hook:
  - its first line is `if (!<session on path>) return true;`;
  - its body sits in try/catch and calls the session's `Abort(reason)`; nothing throws into Harmony;
  - its log lines are `LogWarning` prefixed `RETAIL_ADVENTURE`.
- Randomness:
  - run-layer draws come from the run seed through `StableSeed` streams;
  - in-match draws (Discover pools, host refills, the relay's shuffle) come from the match's seeded game RNG.
- **[LIVE]** marks a client hook or display that only the owner's live test can prove. Each one is in the live-test list
  at the end.

### Commits and models
- Conventional Commits, LF, no BOM, `git add` with explicit pathspecs. Each message ends with exactly:

  ```text
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01A6qc8SzXiLmfi7XzK8BxBs
  ```

  No model names anywhere else. No client dumps, decompiled code, DLLs or wiki page copies.
- Model use:
  - a cheaper model for chunk 1 (transcription) and for the px scripts that only change numbers;
  - the most capable model for Tasks 4, 6, 8, 9, 13, 15 and the final review.

## Review Focus

1. **Plague Lord Health across runs and modes.**
   - Scenario: run 1 loses to Vesh at 150 Health. Run 2 reaches Vesh. Then the owner wins. Then a Heroic run reaches
     Vesh.
   - Expected:
     - run 2 starts Vesh at 150/150 in phase 2, with phase 2's deck and power and no extra draw;
     - the win stores 300 again;
     - the Heroic run reads the Heroic start (Q3) or the shared value, as the Q3 switch says;
     - a tie stores nothing (R8).
   - Tests: Task 8 RU4.6-RU4.9; Task 11 RU7.2-RU7.4; engine-proof TP2.
2. **Two phase thresholds crossed by one hit** (a 250-Health Plague Lord takes 160), and a Flex-plosion "set" to 50 then
   a 1-damage ping.
   - Expected: the deck, power, extras and max Health follow R7 and the Flex-plosion rule.
   - Tests: engine-proof TP3-TP5.
3. **The finale relay.**
   - Scenario: Reno dies on Tekahn's turn; the owner picks Elise and her HP2; then Elise dies to Soul Pyre on her own
     turn with two explorers left.
   - Expected:
     - Elise's deck is deck 1 plus her unlocked signature treasures, and the hand is drawn to full;
     - the Soul Pyre death is a loss of the whole fight;
     - a restart mid-relay replays the fight from its start (no relay state survives a match).
   - Tests: engine-proof TF2-TF6; Task 9 RU5.3-RU5.6.
4. **Heroic separation with the Jr/Sr upgrade.**
   - Scenario: Elise defeats all four Plague Lords in Normal.
   - Expected:
     - her Jr card is offered as Sr in Normal only;
     - Heroic counters, unlocks, crowns, Plague Lord Health (when per mode) and card back 179 never move the Normal
       record, and the other way round.
   - Tests: Task 11 RU7.5-RU7.9.
5. **Tavern edits that change slot meaning.**
   - Pack Mule after a Dismiss of a starter card: only the 9 starter slots left get ULDA_019e.
   - House Special after Tell a Story: the deck is replaced, the twist and passive slots kept, and every old mod gone.
   - Tea Time then a tie: the bonus applies to the next boss fight only, and the tie's retry is that same fight (R10).
   - Tests: Task 10 RU6.3-RU6.8; engine-proof TT4-TT7.

---

## File structure

| File | Responsibility | Task |
|---|---|---|
| `plugin/DungeonRun/Retail/RetailAdventureData.cs` | optional keys: open markers, explorers, loadout treasures, Plague Lords, finale, phase decks, level cut, held bosses, tavern widening | 1 |
| `plugin/DungeonRun/Retail/RetailAdventureValidator.cs` | checks for the new keys | 1-3 |
| `data/retail-adventures/uld-v1.json` | the Tombs run definition, both modes, with sources and open markers | 2, 3, 16-18 |
| `verify/suites/adv/c-retail-uld/` | pure checks RU1-RU8 | 2, 3, 5, 8-11, 14, 16-18 |
| `engine/.../DungeonRun/DungeonRunEncounters.F01.cs`, `F19-F22.cs`, `F24.cs` | the 38 px powers beside their Normal powers | 3 |
| `engine/.../Actions/EncounterRules.cs`, `EncounterRules.F24.cs`, `engine/.../DungeonRun/DungeonRunSetup.cs` | retail phase and relay plan fields and rules | 4 |
| `engine/.../DungeonRun/DungeonRunTavern.cs`, `engine/.../Actions/EncounterRules.Tavern.cs`, `DungeonRunContext.cs` | ULD tavern cards and run edits | 6 |
| `engine/.../DungeonRun/RunCounters.cs` | the six Tombs counters | 7 |
| `tests/engine-proof/TombsRetailProof.cs` | groups tombs-heroic-powers, tombs-plague-lords, tombs-finale, tombs-tavern, tombs-counters | 3, 4, 6, 7, 18 |
| `plugin/DungeonRun/Retail/RetailRun.cs` | explorer runs, phase decks, Plague Lord plans, finale plan, picks, tavern edits, tie | 5, 8-10, 17 |
| `plugin/DungeonRun/Retail/RetailProgress.cs` | chapters, gates, Plague Lord Health store, counters, signature unlocks, Jr/Sr, anomaly, rewards | 11 |
| `tests/progression/AdventureRewardChecks.cs` | card backs 178/179 receipts | 11 |
| `verify/suites/adv/c-retail-uld-run/` | fair-AI fights and runs | 12 |
| `docs/superpowers/specs/2026-12-06-tombs-of-terror-retail-client-map.md` | ULD client members | 13 |
| `plugin/DungeonRun/Retail/RetailKeys.cs` | ULD key projection, loadout and chapter answers, driver decisions | 14 |
| `plugin/RetailAdventureRuntime.cs`, `plugin/NativeAdventureDriver.cs`, `plugin/NativeAdventureChooser.cs`, `plugin/OfflineProbe.csproj`, `plugin/client-bindings.txt` | ULDUM in both modes on the driver | 15 |

---

## Chunk 1: Data (one agent, cheaper model; Tasks 1-2)

### Task 1: Optional keys for explorers, Plague Lords, the finale and open values

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailAdventureData.cs` and `plugin/DungeonRun/Retail/RetailAdventureValidator.cs`.

**Interfaces.** Everything is `internal`, every key is optional in JSON, and an absent key means today's behaviour.

*Open values*
- `RetailOpenValue<T>`, read from JSON `{ open, question, value }` or from a plain value: `string Open`, `string
  Question`, `T Value`, `bool IsOpen`.
- `RetailAdventureData.Open` (`IReadOnlyDictionary<string, string>`: data path -> question id), filled by the parser.
- `RetailAdventureData.OpenAt(string path)` returns the id or null.

*Explorers*
- `RetailClass` gains `List<string> Classes`. A JSON `classes` pair gives a dual class; the loot class filter uses both;
  absent, it is `[Class]`.
- It also gains `int BossWinsSubkey`, `int RunWinsSubkey` and `List<RetailLoadoutTreasure> Signatures`.
- `RetailLoadoutTreasure` (JSON `signatures[]`):
  - `string Card, Upgrade` (Sr id or null);
  - `int Sort`;
  - `string Condition`, one of the constants `SigFree = "free"`, `SigBossWins = "boss-wins"`, `SigPlagueDamage =
    "plague-lord-damage"`, `SigRunWins = "run-wins"`;
  - `int Subkey, Value`;
  - `int UpgradeSubkey, UpgradeValue` (different Plague Lords);
  - `string Source`.
- `RetailClassDeck.Generator` may be a `RetailOpenValue<string>` (the Random deck, Q6).

*Plague Lords*
- `RetailPlagueLords PlagueLords` (JSON `plagueLords`):
  - `List<string> Encounters`;
  - `int NormalStart`;
  - `RetailOpenValue<int?> HeroicStart`;
  - `bool PerChapter`;
  - `RetailOpenValue<bool?> PerMode`;
  - `bool LossKeepsHealth, ResetOnDefeat`;
  - `List<RetailPhaseBand> Phases`: `int Phase, From, To`; the Q12 bands 201-300, 101-200 and 1-100;
  - `bool NoTurnLimit`;
  - `string Source`.

*Phase decks and the level cut*
- `RetailLevelDeck` gains `List<RetailPhaseDeck> Phases`:
  - `int Phase`;
  - `string Hero, Power, HeroicPower`;
  - `int Health`;
  - `List<RetailDeckCard> Normal, Heroic`;
  - `List<string> NormalExtras, HeroicExtras`;
  - `int DrawTo` (0 = none);
  - `string Source`.

  Phase 1 is the entry's own `Normal` / `Heroic` with the extras empty.
- `RetailLevelDeck` also gains:
  - `int ListLevel` and `int BelowLevelRemove`: a list "for level N" loses `BelowLevelRemove` cards at level N-1;
  - `RetailOpenValue<Dictionary<int, int>> PoolSizes` and `RetailOpenValue<string> PoolCopies` (Q4).

*The finale*
- `RetailFinale Finale` (JSON `finale`):
  - `string Encounter`;
  - `int ExplorerHealth`;
  - `Dictionary<string, int> RelayDecks` (explorer -> client DECK id, Q13);
  - `Dictionary<string, List<string>> RelayDeckCards` (from DECK_CARD);
  - `bool ShuffleSignatures, DrawToFull`;
  - `List<string> LossSources` (`ULDA_BOSS_67p3`);
  - `RetailOpenValue<Dictionary<int, string>> HeroicPowers` (phase -> power, Q15);
  - `string Source`.

*Chapters*
- `RetailChapter` gains:
  - `List<RetailHeld> Held`: `string Boss`; `List<int> Levels`; `string Open`;
  - `string FinalBoss`;
  - `string Gate`: constant `GateChaptersCompleted = "chapters-completed"` with `List<int> GateChapters`.

*Tavern*
- `RetailTavern` gains:
  - `List<int> GoldByVisit` (it overrides `Gold` per visit index);
  - `int MaxCost` (default 1 = today's validator rule);
  - `RetailTavernVip Vip`: `string Passive`; `int PlayerBoard, HostBoard, Hand`; `RetailOpenValue<int?> Gold`;
    `List<RetailTavernCard> Cards`;
  - `RetailHouseSpecial HouseSpecial`: `string Card`; `List<List<string>> Decks`; `List<string> Keep` (`KeepTwist =
    "twist"`, `KeepPassive = "passive"`); `RetailOpenValue<string> Choice` (Q8);
  - `RetailOpenValue<RetailTavernDeal> Deal` (Q7: cards dealt, host minion pool, player minions, end);
  - `Dictionary<string, string> DiscoverPools` (card -> pool name; reading R10).
- `RetailTavernCard` gains `string Edit` (the run-edit kind the card makes, for the validator only).

*Other keys*
- `RetailBossHealth BossHealthTable` (JSON `bossHealth` as an object; the string form "printed" stays for DAL):
  `RetailOpenValue<Dictionary<int, int>> Normal, Heroic` (round -> Health, Q1).
- `RetailLoot.Buckets` may be a `RetailOpenValue<string>` (Q9).

*Validator*
- Every open value's id is one of the rulings' open list and its `value` is null.
- Every chapter level's ids are pool encounters (shared or extra), and held ids appear in no level.
- `FinalBoss` is the level-8 (or, for Chapter V, the level-1) id.
- Every `levelDecks` entry's cards, in both lists and every phase and its extras, are implemented and boss-admitted or
  lifted. Each phase's hero and power exist. A phase's `Health` equals its band's cap.
- Plague Lord encounters have three phases. The finale's relay decks hold 30 implemented ids each.
- Signatures: six per explorer, sorts 0-5, conditions as the constants; an `Upgrade` only on the run-wins-1 entry.
- Tavern card costs are within `MaxCost`; House Special has four decks.
- LOOT, GIL, TRL and DAL produce exactly today's errors.

**Steps:**
- [ ] **Step 1: Implement the keys, the parser and the validator lines.** Nothing reads them yet.
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-loot adv/c-retail-gil adv/c-retail-trl
  adv/c-retail-dal`, then `hrun bash verify/bin/runs.sh 1 only` on the same four, then `bash verify/bin/same.sh only` on
  the same four. Expect every check to pass and 0 differing lines.
- [ ] **Step 3: Commit** `refactor(adventures): optional retail data keys for explorers, Plague Lords, the finale and open values (LOOT, GIL, TRL, DAL unchanged)`.

### Task 2: The Tombs data file and its suite

**Files:**
- Create: `data/retail-adventures/uld-v1.json`.
- Create: `verify/suites/adv/c-retail-uld/RetailUld.csproj` (RetailDal.csproj's items; `AssemblyName` `RetailUld`) and
  `verify/suites/adv/c-retail-uld/Program.cs`.
- Modify: `verify/lib/suites.sh`. Add `adv/c-retail-uld` to `BUILD_LIST` (entry 102) and `RUN_LIST` (entry 82), and
  update the two header comments.
- Modify: `plugin/OfflineProbe.csproj`. Embed the file as `SoloStone.Retail.uld-v1.json`.

**Data file.** `schemaVersion` 1, `dal-v1.json`'s layout, every value object with a `source`.

*Identity and heroic block*
- The Global Constraints identity.
- `heroic`: 7 / 1248 / 179 with the `_HEROIC` keys, `gate` chapter-normal-won, and `cardBack` `{ id: 179, name: "Tomb
  Invader", condition: "all-chapters-won", flag: "soloStone" }`.
- `heroic.bossPowers`: the 32 regular-boss px powers of `$S/uld/wiki-decks.txt` on their bosses. The six Plague Lord px
  forms go to the phases below.

*Explorers*
- `classes`: the four explorers in client GUEST_HERO order, with `classes` pairs, the BOSS_WINS and RUN_WINS subkeys, and
  `power` HP1.
- `decks`: four per explorer, from the client DECK and DECK_CARD rows in `data/dungeon-run/reference/client-tables.json`.
  The Random deck has `cards` [] and `generator` open Q6.
- `powers`: HP1 free; HP2 and HP3 with counter names spells-cast / armor-gained (Elise 314 / 315), enemy-hero-damage /
  weapon-attacks (Brann 316 / 317), combos-activated / spell-damage-dealt (Reno 318 / 319), and
  one-health-minions-summoned / mana-overloaded (Finley 320 / 321), at the Global Constraints values (client
  ADVENTURE_HERO_POWER).
- `signatures`: the research §3 table, with the upgrade fields from the client ADVENTURE_LOADOUT_TREASURES rows 1-27.

*Chapters and run rules*
- `chapters`: the five of the Global Constraints, `levels` by encounter id, Jythiros in `held` (levels 5 and 6, open
  Q14), `finalBoss`, and Chapter V's `gate` chapters-completed [1, 2, 3, 4] (Q11).
- `health` `{ start: 15, perWin: 5 }` (Q2).
- `bossHealth` with `normal` and `heroic` open Q1.
- `rounds` 1-8: `pool` [] and `bossManaBonus` 0.
- `bossDraw` uniform with no repeats (DAL Q5).
- `plagueLords`:
  - the four encounters;
  - `normalStart` 300;
  - `heroicStart` open Q3;
  - `perChapter` true;
  - `perMode` open Q3 (values true / false);
  - `lossKeepsHealth` and `resetOnDefeat` true;
  - the Q12 bands;
  - `noTurnLimit` true.
- `finale`:
  - `ulda_67_tekahn`;
  - `explorerHealth` 50;
  - `relayDecks`: each explorer's `ULDA_<Explorer>_Tekanh_Deck_1` DECK row (2569-2580 by name; Reno 2572) and its cards;
  - `shuffleSignatures` and `drawToFull` true;
  - `lossSources` [ULDA_BOSS_67p3];
  - `heroicPowers` open Q15 (phase 3 sourced as ULDA_BOSS_67p3).
- `picks`: (1, passive), (3, treasure), (5, passive), (7, treasure). `treasureOffer` `{ options: 3, distinct: true,
  excludeOwned: true }`.
- `treasurePools`: the 28 treasures (`card` true) and the 30 passives of `$S/uld/pools.txt`.
- `loot`: offers 3, cards 3, distinct buckets, duplicates. `buckets` open Q9, its `question` naming the candidate
  `buckets.json#Tombs of Terror` (88 buckets, 22 per explorer, the wiki's Card Buckets section).
- `tie` "retry", `tieDeal` "reshuffle", `entryGate` client, `runRules` `{ coin: "none", unbuildableRun: "trash" }`.

*Boss decks*
- `levelDecks` for the 77 bosses, from `$S/uld/wiki-resolved.json`:
  - `Normal` / `Heroic` with counts;
  - `pool` kind and `poolSizes` from the "Total cards" (Terraviss Heroic 15 at both levels); Skarik, Water-Toting Murlocs
    and Gorebite have `poolSizes` and `poolCopies` open Q4;
  - `listLevel` and `belowLevelRemove` 5 from each boss's NOTE line;
  - Plague Lords: phases 2 and 3 with their h2 / h3 heroes, p2 / p3 powers, the px forms (37px3, 38px1 as phase 1's
    `heroic.bossPowers` entry, 38px3, 39px2, 39px3, 40px2), lists and extras (`extra: true`);
  - Tekahn: three phases, `drawTo` 9 at phases 2 and 3.
  - Source: the boss's wiki page (`$S/uld/urls.txt`).
- `extraEncounters`: none until Q14.

*Anomaly, tavern and progress*
- `anomaly` `{ pool: the 17, default: "ULDA_713", roll: "chapter-select", modes: [5, 7] }`. Chapter V has `allowsAnomaly`
  false (client wing 2249).
- `tavern`:
  - after rounds [3, 5], `goldByVisit` [2, 3], boards 4 / 4;
  - hosts: Bob `ULDA_BOSS_99h` 40 Health and his names (cosmetic, research §4);
  - the 23 cards with costs and `edit` kinds, and `maxCost` 4;
  - `vip` (ULDA_011; boards 7 / 7, hand 9, Gold open Q7, the three cards);
  - `houseSpecial` (the four decks, keep twist and passive, choice open Q8);
  - `deal` open Q7;
  - `discoverPools` provisional (R10);
  - scenarios 3438 / 3439.
- `counters`: the six new names and the two reused ones, with readings (R9) and `plague-lord-damage`.
- `rewards`:
  - `crownPerChapter` true;
  - `cardBack` `{ id: 178, name: "Titanic Tasks", condition: "all-chapters-won", flag }`;
  - `owed`: per chapter c, `uld-ch<c>-sou`, kind pack, set "Saviors of Uldum", count 3, condition
    `final-boss-fought`, chapter c, mode 5 (R2); and `uld-golden-classic`, pack "Golden Classic", 1,
    all-chapters-won, mode 5.
  - `completion` provisional "plague-lord-defeated" (R1).
- `admissionLifts`: empty until Task 3. `provisional`: R1, R2, R7-R10. The Open section of this plan names each.

**Steps:**
- [ ] **Step 1: Write the failing checks (RU1)** in c-retail-dal's style, loading the shipped file through
  `VerifyPaths.Data`:
  - RU1.1: the identity of both modes and their key names.
  - RU1.2: the four explorers, their classes, guest heroes and subkeys.
  - RU1.3: four decks per explorer in sort order, with BossWins 0 / 8 / 16 / 24. Decks 1-3 equal the client DECK rows.
    The Random deck's generator is open Q6.
  - RU1.4: powers and signatures as the research §3 tables; Jr -> Sr pairs and subkeys 490-493 at 4.
  - RU1.5: five chapters (wings, twists, scenarios, rounds 8 x4 and 1). Every level pool's size is as the Global
    Constraints. Jythiros is in no level and held at III/5 and III/6 with Q14. All 77 other encounters appear exactly
    where `tmpl.txt` puts them.
  - RU1.6: Health 15 / +5. Mana bonus 0 x8. Picks exactly the four. Pools of 28 treasures and 30 passives. Tie retry
    and reshuffle.
  - RU1.7: `levelDecks` has 77 entries.
    - Normal sizes follow research §2's level pattern except the nine irregular lists, which are pinned: Toomba 32,
      Belloc 31, Jar 26, Barim Heroic 31, Winged Guardian Heroic 24, Icarax phase 1 29, Xatma Normal phase 2 31, Xatma
      Heroic phases 1 and 3 27 / 29.
    - Every `belowLevelRemove` comes from a NOTE line.
    - Tekahn has three 40-card phases in each mode.
    - Toomba Normal holds Edwin VanCleef and Skycap'n Kragg.
  - RU1.8: 32 `heroic.bossPowers`, each on a boss whose Normal power is `ULDA_BOSS_NNp`. The six Plague Lord px are on
    their phases.
  - RU1.9: the Plague Lord extras per phase as research §2 (Vesh 5 each, the others 3). The anomaly pool is 17 with
    default ULDA_713. There are 23 tavern cards plus 3 VIP cards, with the research §4 costs.
  - RU1.10: `Open` equals exactly {Q1 x2, Q3 x2, Q4 x6, Q6 x4, Q7 x2, Q8, Q9, Q14, Q15}, each with a null `value`.
  - RU1.11: rewards are 178 / 179, 5 + 1 owed entries, and `Provisional.Count` == 6 (pinned).
  - RU1.12: `Validate(clientKnows: _ => true)` returns exactly the "not boss-admitted" / "not implemented" errors of the
    px powers and of the list cards Task 3 lifts. The list is pinned, and Task 3 empties it.
  - RU1.13 (negatives):
    - a level naming `ulda_99_none` errors with that id;
    - a held boss that also sits in a level errors;
    - an open value with a non-null `value` errors;
    - LOOT, GIL, TRL and DAL data validate as before.
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-uld`. Expect a failure (no file).
- [ ] **Step 3: Write `uld-v1.json`** from the rulings, research §1-§7, `tmpl.txt`, `wiki-resolved.json`, `pools.txt`,
  `r_House_Special.txt` and the client tables. If a pool name maps to no encounter row, the task stops and asks.
- [ ] **Step 4: Run** the build and `hrun bash verify/bin/runs.sh 1 only adv/c-retail-uld`. Expect RU1 all passed.
- [ ] **Step 5: Commit** `feat(adventures): Tombs of Terror run definition, Normal and Heroic, with sources and open values`.

## Chunk 2: Engine, boss content (one agent, most capable model; Tasks 3-5)

### Task 3: Heroic px powers and boss admission (E1, E3)

**Files:**
- Modify: `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunEncounters.F01.cs`, `F19.cs` ... `F22.cs` and
  `F24.cs`. Each px goes beside its Normal power.
- Modify: `data/retail-adventures/uld-v1.json` (`admissionLifts`).
- Test: `tests/engine-proof/TombsRetailProof.cs`, registered as HeistRetailProof is, in group `tombs-heroic-powers`; and
  the c-retail-uld guard `RU2`.

**Interfaces:**
- Produces:
  - the 38 px cards scripted from their CardDefs text and cost;
  - `admissionLifts` with scope boss and source "owner 2026-12-04: boss decks restored to the retail lists", for every px
    power and every list card that `DungeonRunAdmission` refuses for a boss.

**Steps:**
- [ ] **Step 1: Write the failing checks.**
  - RU2: `Validate` returns no error, and every lift is used. The SHA-256 of `data/dungeon-run/*.json`, `loot-v1.json`,
    `gil-v1.json`, `trl-v1.json` and `dal-v1.json` equal the branch base's.
  - TH1: each px power, held by a boss hero in a scripted game, is usable (or auto-casts, as its Normal power does) and
    resolves its text for the boss's side without a fault, at its CardDefs cost.
  - TH2: a px that differs from its Normal power only in numbers shows the px numbers.
  - TH3: the fair AI's view of a px power that reveals or steals cards holds no hidden player card id.
- [ ] **Step 2: Run** `hrun python3 tests/run.py --suite engine-proof` and the c-retail-uld build and run. Expect the new
  checks to fail.
- [ ] **Step 3: Script the powers and the lifts.** A px that needs a rule the engine lacks uses the family's existing
  helpers.
- [ ] **Step 4: Run** engine-proof, c-retail-uld, and `hrun python3 tests/run.py --suite goldens --suite cards`. Then run
  `hrun bash verify/bin/runs.sh 1 only p8f01/c-enc-01 p8f19/c-enc-19 p8f20/c-enc-20 p8f21/c-enc-21 p8f22/c-enc-22
  p8f24/c-enc-24 verify/c-catalog verify/c-admission` and compare with a base run. Every changed line goes to Open O4.
- [ ] **Step 5: Commit** `feat(adventures): Heroic Tombs boss powers and boss admission of the retail lists`.

[LIVE] The px powers render as the client's cards with their costs (live item 6).

### Task 4: Retail Plague Lord phases and the finale relay (E4, E5)

**Files:**
- Modify: `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunSetup.cs`,
  `engine/SabberStoneCore/src/Actions/EncounterRules.cs` and `EncounterRules.F24.cs`.
- Test: engine-proof groups `tombs-plague-lords` and `tombs-finale`.

**Interfaces.** Every field has a default that keeps every existing plan as it is.

*New plan and form fields*
- `RunForm.DrawFirst` (`IReadOnlyList<Card>`, empty): the phase's extras. They are put on top of the new deck and drawn
  after the swap, only when the form is entered by its threshold.
- `RunForm.DrawTo` (int, 0): after the swap the boss draws until its hand holds that many.
- `RunForm.HoldOnSet` (bool, false): a Health "set" (no damage event) never enters the form. The form is checked again at
  the boss's next damage.
- `RunMatchPlan.BossFormStart` (exists) with `BossHealth` = the stored Health: the boss starts in that form at that Health
  as its maximum. It draws no extras and its deck is the form's.
- `RunMatchPlan.NoTurnLimit` (bool, false): no turn cap for this fight. `TurnCap` keeps its positive-value check when
  false.

*Corrupted Blood and the relay*
- Corrupted Blood's copies drawn before a swap land in the new deck (W Plague_Lords). This is checked, and fixed only if
  the existing order breaks it.
- `RunMatchPlan.RelayChoice` (bool, false). When it is true, a dead relay hero is replaced at the start of the player's
  next turn by a choice:
  - first, one of the remaining relay heroes, as a Choose One of their hero cards;
  - then one of that hero's powers among the plan's entries for it (reading R5).
- `RunMatchPlan.RelayChooseFirst` (bool) makes the same choice at the battle's start. ULD map §H decides whether the
  first pick comes from the loadout or from this choice.
- `RunMatchPlan.RelayDrawToFull` (bool, false): after the swap the player draws until the hand is full. When false, the
  existing `RelayDraw` 4 applies.
- `RunMatchPlan.RelayLossSources` (`IList<string>`, empty): the player's hero dying to damage from one of these sources
  while relay heroes remain ends the game as a loss.
- The relay entries' `Deck` is the full list the plan gives: deck 1 plus the unlocked signature treasures. The engine
  shuffles it.

**Steps:**
- [ ] **Step 1: Write the failing checks.** Each runs a scripted game with Plague Lord and Tekahn rows built from
  `uld-v1.json`'s phases. Where a test needs a Health, it uses the sourced 300 / 200 / 100 caps.
  - TP1: damage from 300 to 200 enters phase 2. The deck becomes the phase-2 list and the power becomes p2. The extras
    are drawn: Vesh 5, the others 3. The maximum Health is 200.
  - TP2: a plan with `BossFormStart` 1 and `BossHealth` 150 starts at 150/150 in phase 2, with no extra drawn and phase
    2's deck.
  - TP3: one hit from 250 to 90 follows R7 (each crossed form in order).
  - TP4: Flex-plosion (ULDA_118) sets 250 to 50 and the phase stays. The next 1 damage enters phase 3.
  - TP5: Vesh's Surprise! Murlocs! survives both swaps.
  - TP6: a Corrupted Blood drawn in the turn of a swap leaves 2 copies in the new deck.
  - TP7: `NoTurnLimit` lets a fight pass turn 100.
  - TP8: a plan with no new fields plays exactly as before: c-enc-24 and the combined relay are unchanged (Step 4).
  - TF1: Tekahn at a phase change with 4 cards in hand ends with 9.
  - TF2: an explorer killed on Tekahn's turn is replaced at the player's next turn start by the choice. The three
    remaining hero cards are offered, then that hero's powers.
  - TF3: the new deck equals the given list, shuffled, and the hand is drawn to full.
  - TF4: a Soul Pyre death with explorers left loses the game, and a death from another source does not.
  - TF5: the last explorer's death loses the game.
  - TF6: the fair AI (harness seat) makes the relay choice without a fault.
  - TF7: `RelayChooseFirst` offers four, then powers, before the first mulligan.
- [ ] **Step 2: Run** engine-proof. Expect the new checks to fail.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** engine-proof, goldens, and `hrun bash verify/bin/runs.sh 1 only p8f24/c-enc-24 p8f01/c-enc-01`
  against a base run (0 lines). Then run `hrun bash verify/bin/bp.sh enc24` and `encounters-relay` (0 lines vs baseline).
- [ ] **Step 5: Commit** `feat(engine): retail Plague Lord phases and the Tombs finale relay`.

[LIVE] The client shows the phase change (hero, power, deck counter), the relay choice and the explorer swap (ULD map §F,
§H; live items 5 and 9).

### Task 5: Boss decks per level, mode and phase (E3)

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs`.
- Test: c-retail-uld guard `RU3`.

**Interfaces:**
- `DrawLevelDeck(RetailLevelDeck d, IReadOnlyDictionary<int, int> levelSizes, bool heroic, int round, int seed)` keeps
  its signature and DAL behaviour, and adds:
  - when `d.BelowLevelRemove > 0` and `round == d.ListLevel - 1`, `BelowLevelRemove` cards are removed uniformly
    (`StableSeed`);
  - a `pool` entry whose `PoolSizes` is open returns null;
  - with `levelSizes` absent, every other list is whole.
- `internal static List<string> DrawPhaseDeck(RetailPhaseDeck p, bool heroic)`: the phase's list expanded, whole.
- `internal static string DeckBlock(RetailLevelDeck d, int round)` returns "Q4" when the entry's pool size for the round
  is open, else null.

**Steps:**
- [ ] **Step 1: Write the failing checks (RU3).** For every boss, both modes, every level it appears in, and seeds 1-200:
  - a list is whole except at `ListLevel - 1`, where it is 5 shorter (Zafarr at L5 25, at L6 30);
  - the irregular lists are whole (Toomba 32);
  - a pool boss's size is its `poolSizes` entry (Terraviss Normal 15 at L2, 20 at L3; Heroic 15 at both);
  - the three Q4 bosses give null and `DeckBlock` "Q4" while Q4 is open;
  - no card goes above its count, and every card comes from the mode's list;
  - the same seed, round and mode give the same list;
  - over seeds 1-200 every card of each pool appears;
  - each phase list is whole;
  - a LOOT, GIL, TRL or DAL plan's boss deck is unchanged (`same.sh` 0 lines).
- [ ] **Steps 2-4: Run, implement, run** c-retail-uld, then c-retail-loot, -gil, -trl and -dal (0 lines).
- [ ] **Step 5: Commit** `feat(adventures): Tombs boss decks per level, mode and phase`.

## Chunk 3: Engine, tavern cards and counters (one agent, most capable model; Tasks 6-7)

### Task 6: The ULD tavern cards and their run edits (E6, E7; not the deal)

**Files:**
- Modify: `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunTavern.cs`,
  `engine/SabberStoneCore/src/Actions/EncounterRules.Tavern.cs` and `DungeonRunContext.cs` (the `RunEdit` ops).
- Modify: `DungeonRunSetup.cs` (`RunTavern` fields) and `DungeonRunTombsPassives.cs` (ULDA_011 as a passive with no
  in-match effect).
- Test: engine-proof group `tombs-tavern`.

**Interfaces.** All of these are absent on a DAL tavern plan, so DAL is unchanged.

*New `RunTavern` fields*
- `int HostBoardSize, PlayerBoardSize`, default 4.
- `IList<int> StarterSlots`.
- `IList<string> PowerOptions`.
- `IList<IList<Card>> BombasticDecks`.
- `int HouseSpecialDeck`, default -1: the card cannot be played while it is -1 (Q8).
- `IDictionary<string, IList<string>> DiscoverPools`, keyed "minion", "spell" and "weapon-any".
- `IList<int> KeepSlots` (twist and passive slots).

*New `RunEdit` ops*
- `OpPower = "power"`: a new run power.
- `OpNextFight = "next-fight"`: mana and draw.
- `OpReplaceDeck = "replace-deck"`: an index.
- Costs and buffs use `OpEnchant` with the CardDefs enchantments ULDA_019e, 024e, 603e, 605e and 606e.

*Cards (CardDefs text; effects as run edits)*

| Card | Effect |
|---|---|
| ULDA_912 Recruit | as DALA_901 |
| ULDA_911 Kindle | as DALA_911 |
| ULDA_601 Hiring Replacements | a friendly minion -> remove its slot; Discover from "minion" -> add |
| ULDA_604 Party of Four | Discover from "minion" -> the host board is replaced by minions of that minion type (R10) |
| ULDA_605 Fast Food | every host minion -> add + enchant ULDA_605e |
| ULDA_603 Friendly Smith | Discover from "weapon-any" -> add + enchant ULDA_603e |
| ULDA_019 Pack Mule | enchant ULDA_019e on every `StarterSlots` slot |
| ULDA_602 Study Break | Discover from "spell" -> add + opening |
| ULDA_608 Do the Math | remove every slot whose cost with its run mods is 2 or less (R10) |
| ULDA_606 Work, Work! | a friendly minion -> remove; enchant ULDA_606e on the slots of its board neighbours at that time |
| ULDA_038 Explorer Retraining | Choose One of `PowerOptions` -> `OpPower` |
| ULDA_504 Tea Time | `OpNextFight` mana 4, draw 2 |
| ULDA_024 Upgraded Pack Mule | enchant ULDA_024e on every slot |
| ULDA_607 House Special | `OpReplaceDeck` `HouseSpecialDeck` (KeepSlots stay) |

The 12 DAL cards keep their scripts. Buffs also land on the board entity at once.

**Steps:**
- [ ] **Step 1: Write the failing checks** (`tombs-tavern`). Each runs a scripted tavern game with explicit hands and
  boards.
  - TT1: each of the 14 new cards gives its exact edit list, for example:
    - Hiring Replacements on slot 4 gives remove@4 and add:<discovered>;
    - Work, Work! between slots 2 and 6 gives remove@x, enchant@2:ULDA_606e and enchant@6:ULDA_606e.
  - TT2: a 7 / 7 board plan places seven each.
  - TT3: costs above 1 are paid from the plan's Gold. With 3 Gold, Do the Math (2) and one 1-cost card can both be
    played, but never two 2-cost cards.
  - TT4: Pack Mule touches only `StarterSlots`.
  - TT5: House Special with `HouseSpecialDeck` -1 cannot be played. With index 2 it gives replace-deck:2.
  - TT6: Tea Time gives next-fight mana 4 / draw 2.
  - TT7: Explorer Retraining offers exactly `PowerOptions`.
  - TT8: Party of Four replaces only the host's board, once.
  - TT9: the fair AI plays a ULD visit without a fault.
  - TT10: a DAL tavern plan's edits are byte-equal to before (heist-tavern unchanged).
- [ ] **Steps 2-4: Run, implement, run** engine-proof and goldens.
- [ ] **Step 5: Commit** `feat(engine): Tombs tavern cards and run edits`.

[LIVE] Each ULD tavern card's targeting works with a real mouse drag (AGENTS.md R7; live item 8).

### Task 7: The Tombs run counters (E9)

**Files:**
- Modify: `engine/SabberStoneCore/src/CardSets/DungeonRun/RunCounters.cs`.
- Test: engine-proof group `tombs-counters`.

**Interfaces:**
- `RunCounters.Count` gains these names, with the data's readings (R9):
  - `enemy-hero-damage`: damage the run player's sources deal to the enemy hero, each amount;
  - `weapon-attacks`: attacks by the run player's hero while it holds a weapon;
  - `combos-activated`: Combo effects that resolve for the run player;
  - `spell-damage-dealt`: damage the run player's spells deal, each amount;
  - `one-health-minions-summoned`: minions summoned on the run player's side with 1 Health as they enter;
  - `plague-lord-damage`: damage the run player's sources deal to a Plague Lord hero, each amount, including the
    Gnomebliterator start damage.
- `spells-cast`, `armor-gained` and `mana-overloaded` are reused.

**Steps:**
- [ ] **Step 1: Write the failing checks.**
  - TC1-TC6: one scripted game each. The counted action done three times by the run player and twice by the opponent
    gives the player's total. For example, TC1: three 2-damage hits to the enemy hero give enemy-hero-damage 6.
  - TC7: damage to a non-Plague Lord boss never counts as plague-lord-damage.
  - TC8: the existing 18 Heist counters are unchanged (heist-counters passes).
- [ ] **Steps 2-4: Run, implement, run** engine-proof and goldens.
- [ ] **Step 5: Commit** `feat(engine): run counters for the Tombs unlocks`.

## Chunk 4: Run logic (one agent; Tasks 8-12)

### Task 8: Explorer runs, chapter fights and Plague Lord plans (E4, E10)

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs`.
- Test: c-retail-uld guard `RU4`.

**Interfaces.**

*Run state.* `RetailRunState` appends the members below, each with `ShouldSerialize*` false at its default:
- `[XmlAttribute] string Signature`;
- `List<int> Starter` (moved with their cards by `ApplyEdits`, as `Opening`);
- `RetailNextFight NextFight` (`[XmlAttribute] int Mana`, `[XmlAttribute] int Draw`);
- `[XmlAttribute] int PlagueBank` (Gnomebliterator);
- `[XmlAttribute] int PlagueLordHealth` (0 = not staged).

*Starting a run*
- `internal RetailRunState NewTombsRun(string explorer, int chapter, int deckId, string power, string signature, bool
  heroic, string anomaly, long seed)`:
  - takes the explorer row and the deck's cards, with `Starter` = their slots;
  - adds the signature treasure to the deck (sourced: it is in the run's deck);
  - draws the bosses round by round from `ChapterAt(chapter).Levels[round]`, uniformly, never a held id, no boss twice;
  - for Chapter V, sets the finale encounter;
  - throws `ArgumentException` for a deck, power or signature the data lacks.

*Blocks*
- `internal string Blocked(RetailRunState s)` returns the open id that stops the next step, else null:
  - "Q1": a regular boss fight in the mode, while that mode's table is open;
  - "Q3": a Heroic Plague Lord fight, while `heroicStart` is open;
  - "Q4": `DeckBlock`;
  - "Q6": a Random-deck run;
  - "Q7": a pending tavern visit;
  - "Q9": a pending bundle;
  - "Q15": a Heroic finale.

  `Unplayable` keeps its meaning: data that cannot build.

*Health and the plan*
- `HeroHealth(s)` is unchanged (start 15, +5 per win, `HealthBonus`).
- `BossHealth(s)`:
  - regular boss: `BossHealthTable` for the mode and round;
  - Plague Lord: `s.PlagueLordHealth`;
  - finale: 300 (the hero card).
- `BuildPlan` gives:
  - `GlobalRules` = [chapter twist] + [anomaly when set];
  - for Heroic, `BossHeroPowerId` from `heroic.bossPowers`;
  - `PlayerDeckSlots` with `DeckMods` / `Opening`;
  - `NextFight` as the player's opening bonus, cleared by `RecordOutcome` after a fight that is not a tie (R10);
  - `Counters` = the explorer's counter names plus plague-lord-damage.
- A Plague Lord plan adds:
  - `BossFormStart` = the band of `PlagueLordHealth` minus 1;
  - `BossHealth` = `PlagueLordHealth`;
  - `BossForms` from `Phases`: hero, the mode's power, the mode's list, `DrawFirst` = the mode's extras, `HoldOnSet`
    true;
  - `NoTurnLimit`;
  - `PlagueBank` as the combined mode passes `DungeonRunState.PlagueLordDamage`.
- `MatchSeed` is unchanged.

*Hearthstone*
- An escape outcome (ULDA_111):
  - the card's slot is removed;
  - the round's boss is replaced by a new uniform draw from the same level pool, without the run's bosses;
  - a tavern visit follows (Task 10).

**Steps:**
- [ ] **Step 1: Write the failing checks (RU4).**
  - RU4.1: `NewTombsRun` per explorer, chapter and deck: the hero, power, cards in order with `Starter`, and the
    signature in the deck.
  - RU4.2: 8 distinct bosses, each from its round's pool. No boss appears twice. Jythiros never appears (seeds 1-500).
    Every pool boss is drawn in its level for some seed. Chapter V has one boss, Tekahn.
  - RU4.3: `HeroHealth` runs 15..50.
  - RU4.4: `Blocked` is "Q1" for a regular boss while `bossHealth` is open. Once filled, the plan's Health equals the
    data's (this check reads the file).
  - RU4.5: a Heroic plan has its px power and the Heroic list.
  - RU4.6: a Plague Lord plan at `PlagueLordHealth` 300 / 250 / 150 / 60 has form start 0 / 0 / 1 / 2, `BossHealth` at
    that value, and phase decks and extras by mode.
  - RU4.7: `Blocked` is "Q3" for a Heroic Plague Lord while `heroicStart` is open.
  - RU4.8: `NoTurnLimit` is set on Plague Lord and finale plans only.
  - RU4.9: `PlagueBank` 20 reaches the plan.
  - RU4.10: `GlobalRules` is [twist] or [twist, anomaly]; never an anomaly in Chapter V.
  - RU4.11: `NoCoin`.
  - RU4.12: a Hearthstone escape removes the slot and replaces round 4's boss with another level-4 boss that is not in
    the run.
  - RU4.13: a store round trip keeps the new members. A LOOT, GIL, TRL or DAL run's saved XML has none of the new
    attributes.
- [ ] **Steps 2-4: Run, implement, run** c-retail-uld, then c-retail-loot, -gil, -trl and -dal (0 lines).
- [ ] **Step 5: Commit** `feat(adventures): Tombs explorer runs, chapter fights and Plague Lord plans`.

### Task 9: The Chapter V finale run (E5)

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs`.
- Test: c-retail-uld guard `RU5`.

**Interfaces:**
- `internal RetailRunState NewFinaleRun(bool heroic, string firstExplorer, string firstPower, long seed)`. It is used when
  ULD map §H shows the first pick in the loadout. When the map instead finds the in-match choice, the arguments are null
  and `RelayChooseFirst` is set.
- `internal RunMatchPlan BuildFinalePlan(RetailRunState s, Func<string, IReadOnlyList<string>> unlockedPowers,
  Func<string, IReadOnlyList<string>> unlockedSignatures)`:
  - boss Tekahn with its three phases for the mode, `DrawTo` 9 and `NoTurnLimit`;
  - `PlayerRelay`: one entry per explorer and unlocked power, Health 50, and deck = `RelayDeckCards[explorer]` plus
    `unlockedSignatures(explorer)` (with the Jr/Sr upgrade applied);
  - `RelayChoice`, `RelayDrawToFull` and `RelayLossSources` from the data;
  - no twist unless R4 says so, and no anomaly.
- The outcome:
  - a win ends the run as won;
  - a loss ends it, with no Health stored (W);
  - a tie retries.

**Steps:**
- [ ] **Step 1: Write the failing checks (RU5).**
  - RU5.1: the plan's relay holds 4 explorers x their unlocked powers, each deck 30 + their unlocked signatures, Health
    50.
  - RU5.2: Tekahn's forms carry the mode's lists and `DrawTo` 9.
  - RU5.3: a Heroic finale is blocked "Q15" while open.
  - RU5.4: a lost finale stores nothing, and the next finale starts at 300.
  - RU5.5: the Hearthstone is never in a relay deck.
  - RU5.6: a store round trip mid-finale (PreMatch) rebuilds the same plan.
- [ ] **Steps 2-4: Run, implement, run** c-retail-uld.
- [ ] **Step 5: Commit** `feat(adventures): the Tombs Chapter V finale with the explorer relay`.

### Task 10: Picks, tie, Plague Lord results and tavern edits in the run

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs` (`OpenOffers`, `RecordOutcome`, `ApplyEdits`, `BuildTavernPlan`).
- Test: c-retail-uld guard `RU6`.

**Interfaces:**

*Offers and the tie*
- `OpenOffers`:
  - passives after 1 and 5 and treasures after 3 and 7, three distinct and unowned each;
  - a bundle after every win but the last, while `Blocked` is not "Q9".
- The tie uses the existing `TieDeal` reshuffle path.

*Tavern visits*
- After the picks of rounds 3 and 5 (and after a Hearthstone escape), `s.Tavern` is set. It is `Blocked` "Q7" until the
  deal is filled (chunk 6).
- `BuildTavernPlan` for ULD supplies the parts no question blocks:
  - Gold `GoldByVisit[i]`, or VIP's once Q7 fills it;
  - board sizes 4, or 7 with VIP;
  - `StarterSlots` from `s.Starter`;
  - `PowerOptions`: the explorer's unlocked powers other than the current one (R10);
  - `BombasticDecks` and `HouseSpecialDeck` (-1 while Q8 is open);
  - `DiscoverPools` from the data;
  - `KeepSlots`.
- `ApplyTavernResult` handles the new ops:
  - `OpPower` sets the run power;
  - `OpNextFight` sets `NextFight`;
  - `OpReplaceDeck` keeps `KeepSlots` and replaces every other slot with the chosen deck, with no mods, opening flags or
    `Starter` on the new cards;
  - enchants and removes move `Starter` and mods as in DAL.

*Results*
- A Plague Lord fight's end is reported to the runtime as `RetailPlagueResult { Chapter, Heroic, Outcome, HealthLeft }`,
  and Task 11 stores it.
- A win against a Plague Lord ends the run as won.

**Steps:**
- [ ] **Step 1: Write the failing checks (RU6).**
  - RU6.1: picks as above. A bundle is `Blocked` "Q9" while open.
  - RU6.2: three distinct unowned options.
  - RU6.3: a visit opens after wins 3 and 5 and is `Blocked` "Q7" while open.
  - RU6.4: `ApplyTavernResult` with [remove@0 (a starter slot), enchant on every Starter slot] leaves ULDA_019e on the 9
    remaining starter slots only.
  - RU6.5: replace-deck:2 after an enchant@3:DALA_908e leaves the twist and passive slots, the Bombastic Deck 2 cards,
    and no mod.
  - RU6.6: next-fight 4 / 2 reaches the next boss plan once. A tie retry keeps it, and the following fight has none.
  - RU6.7: `OpPower` changes the next plan's power.
  - RU6.8: a store round trip keeps `NextFight` and `Starter`.
  - RU6.9: a Plague Lord loss at 120 Health reports `HealthLeft` 120. A win reports a win. A tie reports nothing.
  - RU6.10: a DAL tavern visit's result is unchanged (c-retail-dal 0 lines).
- [ ] **Steps 2-4: Run, implement, run** c-retail-uld and c-retail-dal (0 lines).
- [ ] **Step 5: Commit** `feat(adventures): Tombs picks, tie, Plague Lord results and tavern edits`.

### Task 11: Progress, unlocks, Plague Lord Health, signatures, anomaly and rewards

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailProgress.cs` and `plugin/DungeonRun/Retail/RetailRun.cs` (the anomaly draw).
- Modify: `tests/progression/AdventureRewardChecks.cs`.
- Test: c-retail-uld guard `RU7`.

**Interfaces.**

*Progress members.* `RetailProgress` appends the members below, each with `ShouldSerialize*` false at its default:
- `List<RetailPlagueHealth> PlagueHealth` (`[XmlAttribute] int Chapter`, `[XmlAttribute] int Health`);
- `List<RetailPlagueWin> PlagueWins` (`[XmlAttribute] string Explorer`, `[XmlAttribute] int Chapter`);
- `List<int> ChaptersFought`;
- `RetailTombsLoadout Loadout` (`Explorer`, `Chapter`, `DeckId`, `Power`, `Signature`).

`ChaptersWon`, `ChapterWins`, `Counters`, `AnomalyOn` and `AnomalyPreview` are reused from the Heist.

*Plague Lord Health*
- `internal static RetailProgress PlagueStore(RetailAdventureData d, RetailProgress normal, RetailProgress heroic, bool
  heroicRun)`: the record that holds the run's Plague Lord Health. It is the mode's own when `PerMode` is true and the
  Normal record when it is false. While `PerMode` is open it is the mode's own, and a Heroic fight is blocked by Q3
  anyway, so no stand-in is needed.
- `internal static int StagePlagueLord(RetailAdventureData d, RetailProgress store, int chapter, bool heroic)` returns
  the stored Health, or the start value (`NormalStart` / `HeroicStart`).
- `internal static void RecordPlagueResult(RetailAdventureData d, RetailProgress store, RetailPlagueResult r)`:
  - a loss or concede stores `HealthLeft`;
  - a win stores the start value and adds `PlagueWins` (explorer, chapter);
  - a tie stores nothing (R8).

*Other progress rules*
- `RecordFight` adds `CounterValues` as the Heist does.
- `RecordRunEnd`, on a run that reached its final boss, adds `ChaptersFought`. A completed chapter (R1) adds to
  `ChaptersWon` and `ChapterWins` (the crown) and to the explorer's RUN_WINS count.
- `internal static bool ChapterOpen(RetailAdventureData d, RetailProgress mode, RetailProgress normal, int chapter, bool
  heroic, bool unlockEverything)` combines the Heroic gate with Chapter V's `chapters-completed` gate, per mode (Q11, R3).
- `DeckOpen` and `PowerOpen` are reused; BOSS_WINS reads the explorer's subkey count.
- `internal static string SignatureOffered(RetailLoadoutTreasure t, RetailProgress p, string explorer, bool
  unlockEverything)` returns null when locked. It returns `Upgrade` when the distinct `PlagueWins` chapters of the
  explorer reach `UpgradeValue`, else `Card`.
- `EnsureAnomaly` and the `StartHeistRun` pattern give `StartTombsRun(RetailRun rules, RetailProgress p, bool heroic, long
  seed)`.

*Rewards*
- Owed `final-boss-fought` entries go on the first fight against the chapter's final boss, on the Normal record (R2).
- The Golden Classic and card back 178 come on all five chapters won in Normal; card back 179 on all five in Heroic.
- Grants go through `Profile.GrantAdventureCardBack("ULDUM", "titanic-tasks", 178)` and `("ULDUM", "tomb-invader", 179)`
  (Task 15).

**Steps:**
- [ ] **Step 1: Write the failing checks (RU7).**
  - RU7.1: the first Vesh fight stages 300 (Normal).
  - RU7.2: a loss at 150 stores 150, and the next staging gives 150. A win gives 300 again. A tie leaves 150.
  - RU7.3: per chapter: Vesh's store never moves K'zrath's.
  - RU7.4: the `PerMode` switch, tested at true and at false on a data copy (a switch, not a value). True: a Normal loss
    leaves Heroic at its start. False: both modes read one store. While it is open, Heroic is blocked by Q3.
  - RU7.5: decks open at 8 / 16 / 24 boss wins of the explorer, per mode.
  - RU7.6: powers open at their counter values, counted only for their explorer.
  - RU7.7: signatures open at 5 boss wins, 50 plague-lord-damage, and RUN_WINS 1 / 2 / 3.
  - RU7.8: four distinct Plague Lords beaten by Elise in Normal turn ULDA_017 into ULDA_022 in Normal only. Three do not.
    Tekahn never counts (R6).
  - RU7.9: a Heroic win changes no Normal member, and the other way round.
  - RU7.10: Chapter V opens only after Chapters I-IV are won in that mode, and every chapter opens with UnlockEverything.
  - RU7.11: `uld-ch1-sou` is owed once, on the first Normal Vesh fight, win or loss. A Heroic one never owes it.
  - RU7.12: the fifth Normal chapter won grants 178 and owes the Golden Classic once. The fifth Heroic chapter grants
    179.
  - RU7.13: `EnsureAnomaly` draws each of the 17 over seeds 1-2000, and a Chapter V start never carries one.
  - RU7.14 (progression): `GrantAdventureCardBack("ULDUM", "titanic-tasks", 178)` and `("ULDUM", "tomb-invader", 179)`
    write their receipts once, and the reload succeeds.
- [ ] **Steps 2-4: Run, implement, run** c-retail-uld, then c-retail-loot, -gil, -trl and -dal (0 lines), and
  `hrun python3 tests/run.py --suite progression`.
- [ ] **Step 5: Commit** `feat(adventures): Tombs progress, Plague Lord Health, unlocks, signatures, anomaly and rewards`.

### Task 12: Fights and runs with the fair AI

**Files:**
- Create: `verify/suites/adv/c-retail-uld-run/RetailUldRun.csproj` (RetailDalRun.csproj's items; links, not copies) and
  `verify/suites/adv/c-retail-uld-run/Program.cs`.
- Modify: `verify/lib/suites.sh` (`BUILD_LIST` only, entry 103).

**Steps:**
- [ ] **Step 1: Write the harness** in c-retail-dal-run's style.
  - Modes that run now:
    - `MODE=finale` (Normal): each explorer first, N runs;
    - `MODE=plague` (Normal): each Plague Lord from a round-8 state at staged Healths 300 / 250 / 150 / 60, with the
      explorer's deck 1 and 50 Health.
  - Modes that run after chunk 6 (they print `BLOCKED Qn` and exit 0 while a question is open): `MODE=runs N` (CHAPTERS=,
    EXPLORERS=, HEROIC=1), `MODE=decks`, `MODE=ties` and the Heroic modes.
  - Each fight checks:
    - the Health curve and boss Health (from the data);
    - no Coin;
    - the twist and anomaly;
    - phases entered in order with their decks;
    - the relay's deck and Health.
  - The final line is `RETAIL_RUN faults=<n> fallbacks=<n> failed=<n> blocked=<ids>`.
- [ ] **Step 2: Run** the build, then `MODE=finale N=2` and `MODE=plague N=2`. Expect `faults=0 fallbacks=0 failed=0`.
- [ ] **Step 3: Commit** `test(adventures): Tombs finale and Plague Lord fights with the fair AI`.

## Chunk 5: Client map and the driver (one agent, most capable model; Tasks 13-15)

### Task 13: ULD client map

**Files:**
- Create: `docs/superpowers/specs/2026-12-06-tombs-of-terror-retail-client-map.md`. Decompiled sources stay in
  `$S/uld/dec/`, from `$S/dr/dec/full` plus what is missing, with `$S/spike/tools/ilspycmd`.

**Steps:**
- [ ] **Step 1: Write the map.** Each fact is a member signature with its IL offsets, as in the DAL map.
  - §A, the chooser's ULDUM entry: modes 5 and 7, the Heroic lock text and what it reads.
  - §B, the explorer tray: GUEST_HERO 81-84, ADVENTURE_GUEST_HEROES 24-27, PickHeroFirst, ignoreHeroUnlockRequirement,
    unlockEvent 164, and the pick's writes.
  - §C, chapter select:
    - wings 1992 and 2246-2249, events 10000954-958;
    - missions 395, 405-413;
    - SelectChapter, startingSubscene 5;
    - what shows a chapter locked, won, or Chapter V gated per mode;
    - how the client shows a Play the driver refuses (the open-question block).
  - §D, the loadout:
    - ADVENTURE_DECK 93-108, ADVENTURE_HERO_POWER and ADVENTURE_LOADOUT_TREASURES 1-27 with their upgrade fields;
    - the Jr/Sr notices 474 / 475 and subkey 443;
    - the screen order after the treasure;
    - the Random deck's display.
  - §E, anomaly mode: `anomalyModeDefaultCardId` 58856, `allowsAnomaly` per wing, the button above Start.
  - §F, active-run keys: `FINAL_BOSS_HEALTH` 439 per wing and the raid boss Health bar (`displayRaidBossHealth`, the
    raid boss id); the phase display; NEXT_BOSS slots; Health.
  - §G, the tavern: 3438 / 3439, the `ULDA_Tavern` mission entity (disconnect reason, TavernMulligan, hidden mana), VIP's
    seven-a-side board, the Hearthstone escape (mission event 58023, the `ULDA_Dungeon` disconnect).
  - §H, the finale:
    - 3432 / 3437 with `ULDA_Explorers` (200 Health) and deck 2572;
    - whether the first explorer and power come from the loadout or an in-match choice;
    - how the relay choice and the explorer swap display;
    - `ULDA_Dungeon_Boss_67h` events 101-113 not emitted.
  - §I, crowns per chapter (subkeys 299-313, 478-482) and completion flags.
  - §J, the boss prefab `Card_DungeonCrawl_Boss_ULD` and card backs 178 / 179 per mode.
  - §K, the voice-line flags, kept as client marks.
  - §L, Blackrock Crash 574 (rows 1260 / 1266, keys 389 / 390, card back 19): no member or key shared with ULD.
- [ ] **Step 2: Commit** `docs(adventures): client map for the retail Tombs of Terror driver`.

### Task 14: ULD save-key projection and driver decisions

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailKeys.cs`.
- Test: c-retail-uld guard `RU8`.

**Interfaces:**
- `RetailKeys.Server(rules, run, progress, dbId)` keeps its signature. For an explorer adventure it also writes what ULD
  map §B-§F and §I name:
  - with no run: explorer, deck, power and signature unlocks and counters; the Jr/Sr notices; the anomaly keys;
    `FINAL_BOSS_HEALTH` per wing from the Plague Lord store;
  - with a run: the chapter, Health, boss slots, the tavern as the next fight (§G), the treasure options, and the staged
    Plague Lord Health;
  - crowns per chapter and the completion flags.

  LOOT, GIL, TRL and DAL output is unchanged.
- `RetailDriverRules.PlayWithoutRun(d, shrineChosen, loadoutReady)`: a ULD loadout is ready when it has an explorer, a
  chapter, a deck with `DeckOpen`, a power with `PowerOpen`, a signature with `SignatureOffered`, and `ChapterOpen`.
- `RetailDriverRules.BlockedPlay(RetailRun rules, RetailRunState s)` returns the question id the driver refuses Play
  with, else null.
- `EntrySubscene` and `ChapterWingProgress` are reused.

**Steps:**
- [ ] **Step 1: Write the failing checks (RU8).**
  - RU8.1: no run, Normal. A profile with 9 Elise boss wins has deck 2 open and deck 3 locked, the counters and the
    signatures.
  - RU8.2: Heroic gives the same keys, from the Heroic record only.
  - RU8.3: 439 per wing from the store (Vesh 150 -> wing 1992 shows 150).
  - RU8.4: an active round-8 run gives the §F keys.
  - RU8.5: a pending visit gives the §G keys.
  - RU8.6: `BlockedPlay` follows `Blocked`.
  - RU8.7: the `PlayWithoutRun` table.
  - RU8.8: LOOT, GIL, TRL and DAL cases are unchanged (0 lines).
- [ ] **Steps 2-4: Run, implement, run.**
- [ ] **Step 5: Commit** `feat(adventures): Tombs save-key projection and driver decisions`.

### Task 15: Runtime, driver and chooser for ULDUM, Normal and Heroic (E11)

**Files:**
- Modify `plugin/RetailAdventureRuntime.cs`:
  - add `["ULDUM"] = "SoloStone.Retail.uld-v1.json"`;
  - `StartFight` with no run and a ready loadout calls `StartTombsRun`;
  - Chapter V calls `NewFinaleRun` and `BuildFinalePlan`;
  - round 8's PreMatch calls `StagePlagueLord`;
  - a Plague Lord result calls `RecordPlagueResult` on `PlagueStore`;
  - a blocked Play logs `RETAIL_ADVENTURE blocked: owner question Qn` and refuses;
  - keep the selection writes, as the Heist does;
  - grant card backs 178 / 179 by mode.
- Modify `plugin/NativeAdventureDriver.cs`. Each item below is **[LIVE]**:
  - generalise the DAL-only chapter-scenario check (`ChapterScenario`) to ULD's ten scenarios;
  - the explorer tray (§B);
  - chapter select and its Chapter V gate (§C);
  - the loadout with signature treasures and the Jr/Sr notice (§D);
  - the anomaly button (§E);
  - 439 and the raid Health bar (§F);
  - the tavern fight and the Hearthstone escape (§G);
  - the finale and its relay display (§H);
  - crowns, prefabs and card backs (§I, §J);
  - `BlockServerGame` still refuses `QueueForGame`.

  Every newly patched member sits in its session gate.
- Modify `plugin/NativeAdventureChooser.cs`: Tombs of Terror is listed with its two modes when `Rules("ULDUM") != null`
  **[LIVE]**.
- Modify `plugin/OfflineProbe.csproj` (the embed) and `plugin/client-bindings.txt` (every newly patched member).

**Steps:**
- [ ] **Step 1: Implement** per ULD map §A-§K, each hook in its session gate with the try/catch rule.
- [ ] **Step 2: Run** `hrun bash $S/dr/plugin-check.sh $W` (0 errors, base warnings, Mono guard PASS) and `hrun python3
  tests/run.py --suite native-bindings-logic`.
- [ ] **Step 3: Commit** `feat(adventures): retail Tombs of Terror, Normal and Heroic, on the shared driver`.

**Optional interim live test (after chunk 5, before the owner's answers; no suites, no review).** Copy the two DLLs from
the plugin check's Installer build to `$S/uld/live-pre/` and give the owner live items 1-4 and 9 (Normal) below. Everything
else shows its block line.

## Chunk 6: Owner answers (one agent; Tasks 16-18). Runs only after the owner answers Q1, Q3, Q4, Q6, Q7, Q8, Q9, Q14 and Q15.

Each answer is recorded in `$S/uld/uld-owner-rulings.md` before this chunk starts. A ruling that needs behaviour no task
above built makes the task stop and add a step with its own check. A ruling that declines a feature (for example "hide
the Random deck") removes it in data and in the driver's answers, and updates the pinned checks.

### Task 16: Fill the data answers (Q1, Q3, Q4, Q6, Q8, Q9)

**Files:**
- Modify: `data/retail-adventures/uld-v1.json`, `plugin/DungeonRun/Retail/RetailRun.cs` (only where an answer needs
  code), and c-retail-uld.

**Steps:**
- [ ] **Step 1:** Put each answer into its open value with the source `owner <date> Qn`:
  - Q1: the `bossHealth` tables;
  - Q3: `heroicStart` and `perMode`;
  - Q4: the three `poolSizes` and `poolCopies`. When the answer is DAL O16's rule, use `PoolLimit`'s existing path;
  - Q6: the Random deck's `generator`. When the answer is the project generator at starter size, use
    `Shared.GenerateStarter`, as DAL Q7; a dual-class pool is the explorer's `Classes`;
  - Q8: the House Special `choice` (its draw goes on `TavernStream` at the visit, stored in the visit);
  - Q9: `loot.buckets` and the weighting.

  Remove each `open`. RU1.10's pinned set shrinks to what remains (Q7, Q14 and Q15 until Tasks 17-18).
- [ ] **Step 2: Run** c-retail-uld. The checks that read these values now assert the data's values: RU3, RU4.4, RU4.7,
  RU6.1 and RU7.4. Expect all to pass.
- [ ] **Step 3: Commit** `feat(adventures): Tombs owner answers Q1, Q3, Q4, Q6, Q8, Q9`.

### Task 17: The tavern deal (Q7)

**Files:**
- Modify: `uld-v1.json` (`tavern.deal`, `vip.gold`), `plugin/DungeonRun/Retail/RetailRun.cs` (`DrawTavernVisit`'s ULD
  path), and c-retail-uld `RU6`.

**Steps:**
- [ ] **Step 1: Write the checks (RU6.11-RU6.16)** from the answer:
  - the hand size and rule, with VIP adding its three cards;
  - Bob's minion pool and count (4, VIP 7);
  - the player's placed minions (4, VIP 7);
  - Gold 2 / 3 and VIP's value;
  - what ends the visit;
  - a store round trip keeps the visit.
- [ ] **Step 2: Implement** the draw on `TavernStream` and `Blocked` without "Q7". Run c-retail-uld and c-retail-dal (0
  lines).
- [ ] **Step 3: Commit** `feat(adventures): Bazaar Bob's tavern deal (owner Q7)`.

### Task 18: Jythiros (Q14) and Tekahn's Heroic powers (Q15)

**Files:**
- Modify: `uld-v1.json` and c-retail-uld.
- When Q14 is "in", also modify: the engine (a decision by the non-current player inside a match, and a counter of every
  card type: spec 6 content rule), `DungeonRunEncounters.F22.cs` or the family file tools/README.md names,
  `extraEncounters` (`ulda_58_jythiros`, retail only), the fair AI's decision seat for the riddle, and engine-proof
  `tombs-jythiros`.
- When Q15 names powers: the engine power cards (or the reuse the owner rules) and engine-proof `tombs-finale` TF8.

**Steps:**
- [ ] **Step 1 (Q14 in):**
  - Write TJ1-TJ5:
    - Riddle of the Sphinx shows the boss's hand or draw to the player;
    - the player's guess is a decision made on the boss's turn by the non-current player;
    - a right guess counters the card, whatever its type;
    - the shown cards cannot be played by Jythiros, and cost modifiers still apply;
    - the fair AI guesses without a fault.
  - Implement. Move Jythiros from `held` into levels 5 and 6.
  - Run engine-proof, goldens and c-retail-uld; RU4.2 now draws him.
  - **[LIVE]** The riddle's prompt and the guess with a real mouse.
- [ ] **Step 1 (Q14 out):** keep `held`. Drop its `open` and add the source `owner <date> Q14`. RU1.5 stays.
- [ ] **Step 2 (Q15):** fill `finale.heroicPowers`. Script any new power and add TF8 (each Heroic phase power resolves
  for Tekahn's side). RU5.3 now asserts the Heroic finale plan.
- [ ] **Step 3: Run** c-retail-uld. RU1.10's open set is empty. Then run c-retail-uld-run with `MODE=runs N=1`, `MODE=runs
  N=1 HEROIC=1`, `MODE=decks` and `MODE=ties`. Expect `faults=0 fallbacks=0 failed=0 blocked=`.
- [ ] **Step 4: Commit** `feat(adventures): Jythiros and Tekahn's Heroic powers (owner Q14, Q15)`.

## Task 19: Close-out (the orchestrator, after chunk 6)

- [ ] **Step 1: Full suites, once.** Logs go in `$S/uld/final-*.log`.
  - `python3 tests/run.py --ci`.
  - `bash verify/bin/build-all.sh`.
  - `bash verify/bin/runs.sh 1 all` and `bash verify/bin/same.sh`. Every entry must equal the base's, except the lines
    listed for Open O4 and HANDOFF 3.8's open drift.
  - `bash verify/bin/bp.sh` for the Tombs families: enc19a, enc19b, enc20a, enc20b, enc21a, enc21b, enc22a, enc22b,
    enc24, encounters-relay.
  - Task 12's harness, all modes: `N=3`, and `HEROIC=1 N=1`.
  - `bash $S/dr/plugin-check.sh $W`.
  - The release scan of AGENTS.md.

  Ask the owner before the hours-long `final.sh` set.
- [ ] **Step 2: One review** of the branch diff with superpowers:requesting-code-review on the most capable model,
  against the spec, the rulings, the Global Constraints and the Review Focus.
- [ ] **Step 3: One fix batch.** Rerun only the checks the fixes touch, then commit `fix(adventures): review findings`.
- [ ] **Step 4: Handoff.** Write HANDOFF.md section 3.12 "Retail Tombs of Terror". It covers:
  - the flags and provisional readings, and the Open items;
  - the moved lines (O4, not re-recorded);
  - the baseline to record with the owner's yes (c-retail-uld, entry 82);
  - the client-tier suites not run here: native-match with R7 and a live drag of a tavern card and the relay choice,
    native-bindings, engine-proof-client;
  - the known deviations (the HUB hop).

  Commit `docs(handoff): retail Tombs of Terror close-out (3.12)`.
- [ ] **Step 5: Push** `feat/retail-tombs` to the private repository. Copy the two DLLs to `$S/uld/live/` and write
  `$S/uld/how-to-test.md` from the list below.

## Owner's live-test steps

Run `SoloStone.exe dev-update <folder>` with `SoloStone.Plugin.dll` and `SabberStoneCore.dll` from the Installer build.
Start with `UnlockEverything` off, and send back every `RETAIL_ADVENTURE` and `DUNGEON_RUN_PICKER` line. On a PC with
the client, also run `python tests/run.py --client <Hearthstone folder>` (native-match R7, native-bindings,
engine-proof-client).

1. **The other modes.** Fan-made modes, Dungeon Run, Monster Hunt, Rumble Run and the Dalaran Heist behave as in 3.7 and
   3.9-3.11.
2. **The chooser.** Modes -> Solo Adventures lists Tombs of Terror with Normal and Heroic. Heroic shows its client lock
   text until a chapter is completed in Normal. Back and Escape return to the HUB.
3. **Normal with no run.**
   - The explorer tray comes first, with four explorers and none locked.
   - Then the signature treasure (5 of 6 locked on a fresh profile, with their counters), then the Hero Power (HP2 and
     HP3 locked with their counters) and the deck (decks 2-4 locked at 8 / 16 / 24).
   - Then chapter select: I-IV open and V locked until I-IV are completed.
   - The anomaly button above Start shows a preview when turned on (none on Chapter V).
4. **Play while answers are open.** Play on a chapter refuses with `RETAIL_ADVENTURE blocked: owner question Q1`; no
   server game starts (`tried to queue a server game` is a failure).
5. **Chapter play** (after chunk 6):
   - round 1's boss has the answered Health, the ULD boss frame and card back 178, with the chapter's twist (and the
     anomaly) on the board;
   - after each win, Health +5, a bundle, passives after 1 and 5, treasures after 3 and 7;
   - round 8 is the Plague Lord with the raid Health bar;
   - a phase change swaps the hero, power and deck and draws the extras.
6. **Heroic** (after completing that chapter in Normal, or with `UnlockEverything`): the Heroic decks, the px powers at
   their costs, and card back 179. Normal progress is unchanged by Heroic play.
7. **Plague Lord persistence.** Lose to a Plague Lord. The chapter's map shows its Health (439). The next run's Plague
   Lord starts there with that maximum and in that phase. Beating it shows 300 next time.
8. **The tavern** after rounds 3 and 5:
   - the playmat shows the tavern as the next fight;
   - Play opens Bob's table: the intro popup instead of a mulligan, the boards, the dealt cards, 2 / 3 Gold, no enemy
     mana counter, no attacks;
   - each card's targeting works with a real mouse drag;
   - End Turn leaves; the deck list then shows the changes;
   - with VIP: seven a side and the three VIP cards;
   - the Hearthstone treasure escapes to the tavern and the next boss is new.
9. **Chapter V** (UnlockEverything, Normal; this works before chunk 6):
   - Tekahn at 300 with the four explorers at 50;
   - the first explorer and power (loadout or in-match choice, per map §H);
   - signature treasures in the deck;
   - a dead explorer brings the choice at the next turn start, a new deck and a full hand;
   - Soul Pyre killing an explorer with others left ends the fight as a loss;
   - Tekahn draws to 9 at each phase change.
10. **A completed chapter.** The explorer's crown on that chapter. Packs are owed at the first fight against the
    chapter's final boss (shown as owed). All five Normal chapters grant Titanic Tasks (178) once and owe the Golden
    Classic. All five Heroic chapters grant 179 once.
11. **A lost run and a restart.**
    - A lost run shows the run-end screen.
    - A restart mid-run (playmat, open offer, mid-match, before a tavern visit, mid-finale) keeps the same round, boss,
      deck, mods, Health, offers and staged Plague Lord Health.

## Open

### Owner questions
None of these is filled by a guess; chunk 6 fills them.

| Question | What it decides | What it blocks now |
|---|---|---|
| Q1 | Regular boss Health per level, Normal and Heroic | Every regular boss fight |
| Q3 | Heroic Plague Lord start Health; Plague Lord Health stored per mode or shared (switch) | Heroic Plague Lord fights |
| Q4 | Draw size and copy rule for Skarik, Water-Toting Murlocs and Gorebite | Those fights |
| Q6 | The Random deck (ULDA_900-903) | That deck |
| Q7 | The tavern deal: cards dealt, VIP Gold 6 or 7, Bob's minion pool, placed minions, the visit's end | Every visit, so runs past round 3 |
| Q8 | House Special's deck choice | The card stays unplayable (`HouseSpecialDeck` -1) |
| Q9 | Loot bundle pools and draw per explorer | Bundles, so runs past round 1 |
| Q14 | Jythiros in or out | He stays out of every pool |
| Q15 | Tekahn's Heroic phase 1 and 2 Hero Powers | The Heroic finale |

Note on Q9: `data/dungeon-run/reference/buckets.json` already holds "Tombs of Terror" with 88 buckets (22 per explorer,
`membership` "published", source the wiki's Card Buckets section), which research §4 did not use. The owner may settle
the pools by confirming them; the draw rule is still the owner's.

### Readings
Provisional readings the plan had to make. Each is in `uld-v1.json` "provisional" where it is data. Please confirm or
correct each one.
- **R1 "Completing a chapter".** The plan reads it as defeating the chapter's Plague Lord (Tekahn for Chapter V). The
  client counts a Plague Lord defeat as the class RUN_WINS ("Defeat a Plague Lord"); HSTD says packs need only the fight.
  This reading gates Heroic, Chapter V, crowns, the card backs and the Golden Classic.
- **R2 Packs.** 3 Saviors of Uldum packs per chapter, owed on the first fight against its final boss, win or loss (HSTD),
  on the Normal record only (as DAL Q10's mode).
- **R3 Heroic Chapter V.** It needs Heroic Chapters I-IV completed (Q11) and Normal Chapter V completed (client 1248's
  rule for every chapter).
- **R4 Chapter V's twist.** WING 2249 names ULDA_801. The plan applies no twist in the finale (Tekahn's page lists none).
  Confirm, or apply ULDA_801.
- **R5 The relay choice.** Each later choice is an explorer, then one of its unlocked powers (the start-of-battle pattern;
  the wiki's Elise/Brann bug note implies a power offer). The first pick comes from the loadout or an in-match choice, as
  ULD map §H finds.
- **R6 Tekahn and the counters.** The finale moves no explorer's RUN_WINS, different-Plague-Lords count or
  plague-lord-damage counter (no single explorer plays it). The four chapter Plague Lords are the "Plague Lords" of the
  signature unlocks and the Jr/Sr upgrade.
- **R7 Several thresholds and banked damage.**
  - One hit that crosses two thresholds enters each crossed phase in order, with both phases' extras (as the engine's
    form resolution).
  - The Gnomebliterator's banked damage at the fight's start is damage in the fight: it can change the phase, with
    extras.
- **R8 Ties and concedes against a Plague Lord.** A tie stores nothing (Health as before the fight). A concede stores the
  Health left (as a loss).
- **R9 Counter readings.**
  - enemy-hero-damage = damage the run player's sources deal to the enemy hero.
  - weapon-attacks = hero attacks while holding a weapon.
  - combos-activated = Combo effects that resolve.
  - spell-damage-dealt = damage the run player's spells deal.
  - one-health-minions-summoned = minions with 1 Health as they enter.
  - plague-lord-damage = damage the run player's sources deal to a Plague Lord, including the banked damage.
- **R10 Tavern card readings.**
  - Discover pools: Hiring Replacements "minion" and Study Break "spell" are the run's draftable cards of the explorer's
    two classes, as DAL's tavern pools; Friendly Smith "any class" is every admitted collectible weapon.
  - Party of Four's "type" is the discovered minion's minion type, its replacements drawn from that type's admitted
    collectible minions; a minion with no type is not offered.
  - Do the Math reads the cost with run mods.
  - Explorer Retraining offers the explorer's unlocked powers other than the current one.
  - Tea Time: 4 empty Mana Crystals at the fight's start and 2 extra cards in the opening hand, for the next boss fight
    only, its tie retries included.
  - Work, Work!'s "adjacent" means the board neighbours of the chosen minion at the time.
- **R11 Carried-over Heist and general rulings.** Applied where the research assumed them: the counters (DAL O2), one form
  per boss and no repeats (DAL Q5), tie reshuffle (DAL Q3), offers of three distinct and unowned (DAL Q11), boss lists
  played whole (DAL O11), no Coin, and unbuildable runs trashed. Say if any should differ for Tombs.

### Other
- **O4.** Verify, golden or baseline lines that move only because this branch scripted new cards (38 px powers, the ULD
  tavern cards, ULDA_011, the six counters). They are not re-recorded (owner O4); Task 19 lists them.
- **Card backs.** 178 Titanic Tasks and 179 Tomb Invader are assigned by id convention (flag), as Heist Q10.
