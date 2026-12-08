# Retail Monster Hunt (The Witchwood) with the Final Challenge on the client's own screens (step 3) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. The owner's lean rules apply: one agent per
> chunk (four chunks below), narrow checks while working, no per-task review; full suites, one review and one fix batch
> at the end (Task 13). Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The owner opens Monster Hunt (AdventureDbId 423, GIL, mode DUNGEON_CRAWL 5) from the client's Solo Adventures
screen and plays it as retail: the four hunters on the client's adventurer picker, the retail 10-card starters and Hero
Powers (Toki's Temporal Loop included), real local matches against each round's boss with its wiki deck, the 10 +5
Health curve, passive, treasure, loot and boss-drop picks on the native playmat, crowns per hunter; then the Final
Challenge (mode 6) against Hagatha with Shaw's start and the three hero cards, and the Monster Hunter card back. Run and
progress survive a restart, and the Dungeon Run and the combined mode are unchanged.

**Architecture:**
- The retail layer built for the Dungeon Run (`plugin/DungeonRun/Retail/*`, `RetailAdventureRuntime`,
  `NativeAdventureDriver`, `NativeAdventureChooser`, `LocalProfile.GrantAdventureCardBack`) is generalised only where
  Monster Hunt needs it. Every new data key is optional and defaults to today's behaviour, so `loot-v1.json` parses to the
  same rules and `c-retail-loot` prints byte-identical output.
- Monster Hunt's run definition is a second data file, `data/retail-adventures/gil-v1.json`. The Final Challenge is a
  block of that file and a small pure rules class beside `RetailRun`, recorded under (GIL, mode 6).
- Engine work is new content or plan fields that default off, so combined-mode fights, goldens and baselines do not move:
  Temporal Loop reuses the engine's snapshot restore and the client's `GAME_RESET` history already proven by the Time
  Travel Rewind cards.

**Tech Stack:** C# (net48 plugin, LangVersion latest; net10 verify suites and tests), Harmony patches by reflection,
SabberStoneCore engine, XmlSerializer sidecar saves, JSON data.

**Spec:** `docs/superpowers/specs/2026-12-04-retail-solo-adventures-design.md` (sections 2, 3, 5.1-5.4, the "Monster Hunt"
row and the content rules of 6, 7, order-of-work step 3). Binding inputs, in this order: the owner's rulings
`$S/mh/mh-owner-rulings.md` (2026-12-05; Q1-Q10 for Monster Hunt, M5-M7 and I1 for shared run behaviour), then the spec,
then the research `$S/mh/mh-research.md` (values, sources, engine work E1-E8; "research §N" below). Model and reused work:
`docs/superpowers/plans/2026-12-04-dungeon-run-retail.md` ("DR plan") and HANDOFF.md 3.7. The Dungeon Run client map
`docs/superpowers/specs/2026-12-04-dungeon-run-retail-client-map.md` ("LOOT map") stays binding; Task 10 writes the GIL
addendum `docs/superpowers/specs/2026-12-05-monster-hunt-retail-client-map.md` ("GIL map §X").

## Global Constraints

- Shorthand: `S=/tmp/claude-0/-home-user-SoloStone-wip/17cd0c92-5ca0-5f23-99aa-03b6556206e0/scratchpad`; `W=` the execution
  worktree, branch `feat/retail-monster-hunt` from `wip/retail-mh` (this plan's commit). `hrun <cmd>` means
  `HRUN_WAIT=86400 bash $S/hrun.sh <cmd>`; every build and test runs through it. Logs go to `$S/mh/*.log` and are read
  only on failure. Never push from a chunk; Task 13 pushes.
- Owner's rule: copy retail's final patched state. Never invent a rule, pool, deck, value or reward. Every data value names
  its source (wiki page, Blizzard article, client row or `owner 2026-12-05 Qn`). A value no source or ruling settles goes
  to the "Open" list at the end of this plan; a task that needs it stops and asks, it never fills one in.
- The Dungeon Run does not change: `loot-v1.json` is untouched, `c-retail-loot`'s output stays equal to its baseline
  (`bash verify/bin/same.sh only adv/c-retail-loot` gives 0 differing lines), and a LOOT run saves the same XML bytes.
- The combined mode does not change: `data/dungeon-run/*.json` (including `reference/buckets.json` and
  `encounters-v1.json`), `dungeon-run.xml`, `tests/goldens` and the combined game output in `verify/baseline` stay as they
  are. Toki's combined class row keeps the Mage basic power. No golden or baseline is re-recorded to hide a change; a
  baseline line that changes only because a card became scripted is listed for the owner (Open O7).
- Monster Hunt values pinned by the rulings and research (each is a data value with its source):
  - four hunters, all unlocked: Tess Greymane ROGUE `GILA_500h3`/`GILA_500p2`, Darius Crowley WARRIOR `GILA_600h`/`GILA_600p`,
    Houndmaster Shaw HUNTER `GILA_400h`/`GILA_400p`, Toki MAGE `GILA_900h`/`GILA_900p`; no power upgrades; the ten-card
    starters of research §3; Darius starts with two Cannons, one at each board edge (Q8, the engine's existing start);
  - hero Health 10, +5 per win (45 for the eighth boss); Potion of Vitality doubles at match start only (M6);
  - eight rounds, pools of research §1; round 8 is drawn uniformly from the hunter's own nemesis plus Azalina, Forlorn
    Lovers, Groddo, Raeth and Scarecrow (Q1); uniform draw, no boss twice in a run (Q10);
  - a boss has its client hero card's Health and its one wiki deck in every round (Q2; nemesis `healthOffset` is not
    applied); decks exactly as the wiki lists them, 10 to 45 cards (Q3), run deck cap max(40, size);
  - the round-8 boss and Hagatha start with 2 extra Mana (Q10); the player always goes first and nobody gets The Coin (I1);
    a tie is a loss; a loss ends the run (Q10);
  - passives after rounds 1 and 5, treasures after 3 and 7, a loot pick after every won round but the last; three distinct
    synergy-weighted buckets (as DR Q8); three distinct unowned treasure options; hunter passives and treasures only for
    their hunter (Q10);
  - boss drop: after a win over a boss with a drop, one of the three offers of that round's pick is the boss's card (Q4,
    reading in Open O2); Sack of Gnomes keeps the project's six Gnomes (Q9);
  - Temporal Loop restores the whole game as at the start of the player's turn after its draw, random results re-roll, once
    per turn (Q5);
  - Final Challenge: entry after a won run with each of the four hunters plus the client's own adventure gate (Q7); start as
    Shaw with 20 Health (Q6) and his 12 cards; the three other hunters' hero cards in hand at Start of Game, each +5 Armor;
    Hagatha 100 Health, Bewitch, 40 cards, 2 extra Mana; the Monster Hunter card back 131 once on her defeat; no packs owed.
- Shared run behaviour from the Dungeon Run follow-up (rulings I1, M5, M7; built on `wip/dr-followup` for LOOT): no Coin,
  a stored run that no longer builds is trashed (not a loss), one form per boss. Monster Hunt uses the same behaviour
  (Task 6) without relying on that branch's code: whichever lands second adopts the other's names; one implementation.
- Never write the client's retail save data. GIL keys (server `ADVENTURE_DATA_SERVER_GIL` 31, client
  `ADVENTURE_DATA_CLIENT_GIL` 43, shared by modes 5 and 6) are answered only in the client's memory cache, only while a
  driver session for GIL is on its path, cleared when it ends and mirrored into `retail-adventures.xml`.
- `plugin/DungeonRun/**` references no client, Unity, `LocalProfile` or `LocalCardCatalog` type. Client-facing code compiles
  against the owner's references and passes `bash $S/dr/plugin-check.sh $W`: 0 errors, Installer warnings at 76 (LOOT map
  header), Mono guard PASS.
- Every client hook: first line `if (!<session on path>) return true;`, body in try/catch calling the session's
  `Abort(reason)`; nothing throws into Harmony. Log lines are `LogWarning` prefixed `RETAIL_ADVENTURE`.
- Randomness comes from the run seed through `StableSeed`; offers are drawn once and stored.
- **[LIVE]** marks a client hook or display whose behaviour only the owner's live test can prove. Each one is in the
  live-test list at the end.
- Commits: Conventional Commits, LF, no BOM, `git add` with explicit pathspecs. Each message ends with exactly:

  ```text
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01A6qc8SzXiLmfi7XzK8BxBs
  ```

  No model names anywhere else. No client dumps, decompiled code or DLLs.
- Model use: chunk 1 and the mechanical deck data of Task 3 can run on a cheaper model; Task 4 (Temporal Loop) and the
  final review use the most capable one.

## Review Focus

1. A Temporal Loop pressed mid-turn after cards, attacks, a Secret or a Discover: the client shows exactly the restored
   board, hand and Mana, the next draw does not change, a second press that turn is refused, and nothing desyncs. Tests:
   Task 4 engine-proof TL1-TL8 and the transport proof; live item 6.
2. A restart while a restart-capable fight is open (Rewind or Alternate Timeline staged, mid-match, on the HUB hop): the
   same round resumes with the right Health (Rewind: the fight's start; Alternate Timeline: the carried damage), Rewind is
   gone, nothing is counted twice. Tests: Task 5 RG3.20-RG3.26 store round trip.
3. A boss drop offered and the run restarted before the pick: the same three offers return, the drop card lands in the
   deck once, and a drop is never offered for the round-8 boss. Tests: Task 7 RG3.12-RG3.15.
4. The Final Challenge and a mode-5 run on the same keys 31/43: entering one never shows the other's deck, picks or crowns;
   a run started while a Final Challenge attempt is pending keeps both; the card back is granted once. Tests: Task 8
   RG5, Task 11 RG6.7-RG6.9.
5. A stored Monster Hunt run that can no longer be built (a boss or card dropped by a later data change): it is trashed
   with a logged reason, the player starts fresh, no loss is recorded, the Dungeon Run record is untouched. Tests: Task 6
   RG4.4-RG4.6.

---

## File structure

| File | Responsibility | Task |
|---|---|---|
| `plugin/DungeonRun/Retail/RetailAdventureData.cs` | optional keys for a second adventure (class pools, titles, drops, lifts, restarts, final challenge, shared behaviour) | 1 |
| `plugin/DungeonRun/Retail/RetailAdventureValidator.cs` | checks for the new keys | 1, 2 |
| `data/retail-adventures/gil-v1.json` | Monster Hunt run definition with sources | 2, 3 |
| `verify/suites/adv/c-retail-gil/` | pure checks RG1-RG6 | 2, 3, 5-8, 11 |
| `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunMonsterHunt.cs`, `.F01.cs`, `DungeonRunDeferrals.cs` | GILA_506t, GILA_900p, GILA_900h2 | 3, 4 |
| `engine/SabberStoneCore/src/Model/TurnLoop/Game.TurnLoop.cs` (new) | Temporal Loop baseline and restore | 4 |
| `plugin/NativeMatch.cs` | a turn-loop `GAME_RESET` payload | 4 |
| `tests/engine-proof/MonsterHuntRetailProof.cs`, `tests/transport-invariants/TemporalLoopTransportProof.cs` | engine and history proofs | 3, 4, 8 |
| `plugin/DungeonRun/Retail/RetailRun.cs` | restarts, class pools, drops, shared behaviour | 5, 6, 7 |
| `plugin/DungeonRun/Retail/RetailFinalChallenge.cs` (new) | the mode-6 fight's rules and plan | 8 |
| `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunSetup.cs`, `Actions/EncounterRules.HeroCards.cs` | plan fields `NoCoin`, `PlayerOpeningPassives` | 6, 8 |
| `plugin/DungeonRun/Retail/RetailProgress.cs`, `RetailKeys.cs` | crowns per hunter, the Final Challenge gate and grant, GIL key projection | 7, 8, 11 |
| `verify/suites/adv/c-retail-gil-run/` | whole runs and the Final Challenge with the fair AI | 9 |
| `docs/superpowers/specs/2026-12-05-monster-hunt-retail-client-map.md` | GIL client members (addendum) | 10 |
| `plugin/RetailAdventureRuntime.cs`, `plugin/NativeAdventureDriver.cs`, `plugin/NativeAdventureChooser.cs`, `plugin/OfflineProbe.csproj` | GIL data, mode 6, adventurer picker, wing progress | 12 |

---

## Chunk 1: Data (one agent; Tasks 1-2)

### Task 1: Optional keys for a second adventure

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailAdventureData.cs`, `plugin/DungeonRun/Retail/RetailAdventureValidator.cs`

**Interfaces (all `internal`, every new key optional in JSON):**
- `RetailClass`: `string Name`; `int GuestHero` (0 when none; the client `ADVENTURE_GUEST_HEROES.guestHeroId`).
- `RetailRound`: `Dictionary<string, List<string>> ClassPools` (JSON `classPools`: class -> extra encounter ids added to
  `Pool` for a run of that class). `RetailRun.PoolFor(RetailRound r, string cls)` returns `Pool` plus that list.
- `RetailLoot`: `Dictionary<string, string> Titles` (JSON `loot.titles`: bucket label -> title card id, used when
  `buckets.json` has no `labelCardId`). `ParseBuckets(string bucketsJson, string bucketSource, IReadOnlyDictionary<string,
  string> titles)`; a bucket with neither throws naming the label.
- `Dictionary<string, RetailBossDrop> BossDrops` (JSON `bossDrops`: encounter id -> `{ card, source }`).
- `List<RetailLift> AdmissionLifts` (JSON `admissionLifts`: `{ id, scope: "boss"|"player", source }`): cards this
  adventure's plans may hold although the combined admission table rejects them. Used only by the retail validator and
  retail plans; `DungeonRunAdmission` is unchanged.
- `RetailRestarts Restarts` (JSON `restarts`: `{ alternateTimelinePerFight, source }`), null when absent.
- `RetailFinalChallengeData FinalChallenge` (JSON `finalChallenge`), null when absent: `int ModeId`, `int AdventureDataId`,
  `string Encounter`, `string Hero`, `string Power`, `int Health`, `List<string> Deck`, `List<string> OpeningPassives`,
  `List<RetailHeroCard> HeroCards` (`Hero`, `Deck`, `Passives`), `int BossManaBonus`, `string Gate`, `string Source`.
- `RetailRunRules RunRules` (JSON `runRules`: `{ coin: "default"|"none", unbuildableRun: "block"|"trash", source }`); absent
  means "default" and "block" (today's LOOT behaviour).
- Constants: `ConditionFinalChallengeWon = "final-challenge-won"`, `GateAllClassesWon = "all-classes-won"`.
- Validator additions: a class pool names a class of the data and GIL-style encounters as `Pool` does; a drop's encounter is
  in some pool and its card is implemented and client-known; a lift names an engine card; the final challenge's encounter is
  in no round, its hero, power, deck, passives and hero cards are known (deck and hero-card decks implemented), its gate is
  a known constant.

- [ ] **Step 1: Implement the keys, the parser and the validator lines.** No behaviour reads them yet except
  `PoolFor` (used by `NewRun` in place of `round.Pool`) and `ParseBuckets`' titles.
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-loot && hrun bash verify/bin/runs.sh 1 only
  adv/c-retail-loot && bash verify/bin/same.sh only adv/c-retail-loot`. Expect 104 passed, 0 failed, 0 differing lines.
- [ ] **Step 3: Commit** `refactor(adventures): optional retail data keys for a second adventure (Dungeon Run unchanged)`.

### Task 2: The Monster Hunt data file and its suite

**Files:**
- Create: `data/retail-adventures/gil-v1.json`
- Create: `verify/suites/adv/c-retail-gil/RetailGil.csproj` (RetailLoot.csproj's items; `AssemblyName` `RetailGil`),
  `verify/suites/adv/c-retail-gil/Program.cs`
- Modify: `verify/lib/suites.sh` (`adv/c-retail-gil` in `BUILD_LIST` and `RUN_LIST`), `plugin/OfflineProbe.csproj` (embed
  `gil-v1.json` as `SoloStone.Retail.gil-v1.json`)

**Data file (`schemaVersion` 1, layout of `loot-v1.json`, every value object with `source`):**
- Identity: `adventure` "GIL", `adventureDbId` 423, `modeId` 5, `adventureDataId` 1159, `bossCardBack` 131.
- `classes`, client sort order: ROGUE (tagClass 7, Tess), WARRIOR (10, Darius), HUNTER (3, Shaw), MAGE (4, Toki), each with
  `name`, `hero`, `power`, `guestHero` (from `client-tables.json` ADVENTURE_GUEST_HEROES of adventure 423), `starter`
  (research §3 ids), no `upgradedPower`.
- `health` `{ start: 10, perWin: 5 }`; `bossHealth` `{ rule: "printed" }` (owner Q2); `bossDraw` uniform, no repeats (Q10).
- `rounds`: research §1's table; `bossManaBonus` 2 on round 8 (Q10), 0 elsewhere. Round 8 `pool` is the five shared bosses
  and `classPools` `{ ROGUE: [gila_60_shivers], WARRIOR: [gila_59_godfrey], HUNTER: [gila_49_glinda], MAGE:
  [gila_48_infinite_toki] }` (Q1).
- `picks` (1 passive, 3 treasure, 5 passive, 7 treasure); `treasureOffer` 3, distinct, exclude owned (Q10).
- `treasurePools`: `passives` (13 general + 8 hunter entries with `classes`), `treasures` (25 general + 19 hunter entries
  with `classes`); research §5. An id with no shared run treasure (GILA_506t Bandage) is a `"card": true` entry.
- `loot`: as `loot-v1.json` with `bucketSource` "buckets.json#Monster Hunt", `titles` for the 22 Darius and Toki labels
  (GILA_Darius_01..11, GILA_Toki_01..11 by name, research §4), weighting synergy (Q10, reading as DR's provisional).
- `bossDrops`: the nine of research §5 (Grubb 23t, Gnomenapper 26t2, Experiment 27t, Sazzmi 29t, Scarecrow 33t, Chupacabran
  35t, Wharrgarbl 37t, Damph 43t, Raeth 57t), source `owner 2026-12-05 Q4`.
- `tie` loss; `entryGate` client (Q10); `runRules` `{ coin: "none", unbuildableRun: "trash" }` (I1, M5).
- `rewards`: crowns per class; `cardBack` `{ id: 131, name: "Monster Hunter", condition: "final-challenge-won" }`; `owed` [].
- `finalChallenge`: mode 6, row 1162, encounter `gila_61_hagatha`, hero `GILA_400h`, power `GILA_400p`, Health 20 (Q6),
  Shaw's 12 cards, `openingPassives` [LOOTA_801, GILA_415, GILA_506], `heroCards` Toki `GILA_900h2`, Darius `GILA_600h2`,
  Tess `GILA_500h4` with their 12 cards and three passives (research §7), `bossManaBonus` 0 (the row's own `start.bossMana`
  gives Hagatha's 2; Task 8 pins the total), `gate` "all-classes-won" (Q7).
- `restarts`: left out until Open O1 is ruled (Task 5 requires it before Infinite Toki can be fought).
- `bossDecks`, `admissionLifts`: empty until Task 3.
- `provisional`: `loot.weighting` (DR Q8 reading), `bossDrops` (Open O2 reading).

- [ ] **Step 1: Write the failing checks (RG1)** in c-retail-loot's style, loading the shipped file through `VerifyPaths.Data`:
  - parses; 4 classes in the order above; every starter 10 ids; no `upgradedPower`; Health 10 / +5;
  - 8 rounds; round sizes with class pool for each class: 3, 8, 12, 16, 16, 8, 11, 6; round 8 holds exactly the class's
    nemesis plus the five; the union of all pools and class pools is the 46 GIL encounters, `gila_61_hagatha` in none;
  - `bossManaBonus` 2 on round 8 only; `PrintedHealth` per research §1 for every pool boss (nemeses 75/60/50/60, Pete 40);
  - picks exactly [(1,passive),(3,treasure),(5,passive),(7,treasure)]; passives 21, treasures 44; every hunter entry names
    one class; buckets 44, 11 per class, every title resolved;
  - 9 drops; the final challenge block has 12-card decks for Shaw and each hero card, 3 passives each, Health 20;
  - `tie` loss, card back 131 with condition final-challenge-won, `owed` empty;
  - `Provisional.Count` == 2 (pinned; lowered as rulings land);
  - `Validate(clientKnows: _ => true)` returns only the errors of the cards Task 3 and Task 4 script (GILA_506t,
    GILA_900p, GILA_900h2), listed in the check so the count is pinned; Task 4 drops that list to empty;
  - negative copies: a class pool naming `gila_99_none` errors with that id; a drop for an encounter in no pool errors.
- [ ] **Step 2: Run** `hrun bash verify/bin/builds.sh only adv/c-retail-gil`. Expect a failure (no file).
- [ ] **Step 3: Write `gil-v1.json`** from research §1, §3-§8 and the rulings, with sources.
- [ ] **Step 4: Run** the build and `hrun bash verify/bin/runs.sh 1 only adv/c-retail-gil`. Expect RG1 all passed.
- [ ] **Step 5: Commit** `feat(adventures): Monster Hunt run definition with sources`.

## Chunk 2: Engine cards, boss decks and restarts (one agent, most capable model; Tasks 3-5)

### Task 3: Wiki boss decks, Infinite Toki, Bandage and the boss drops (E2, E3, E4)

**Files:**
- Modify: `data/retail-adventures/gil-v1.json` (`bossDecks`, `admissionLifts`)
- Modify: `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunMonsterHunt.cs` (GILA_506t Bandage, scripted to its
  client text)
- Modify, only if a drop card's script assumes the boss is its controller: its family file (F10, F11, F12, F23)
- Test: `tests/engine-proof/MonsterHuntRetailProof.cs` (registered like CardsWave10Proof); c-retail-gil guard `RG2`

**Interfaces:**
- Produces: `bossDecks` entries read by `RetailRun.BossDeckOf` (existing); `admissionLifts` read by the retail validator.

Decks to write (research §2 differences 1-5; lists in `data/dungeon-run/reference/encounters/F01, F10, F11, F12,
F23.json`, the wiki lists): the 16 "extended" bosses at their wiki size (10 Mangy Wolf, Rottooth; 12 Gobbles; 20 the
other 13); Gnomenapper 32, Experiment 3C 45, Shudderwock 31, Grum, Whisperer, Sephira, Captain Shivers with their
original cards restored; Grubb's wiki list (ogres restored) and no Chuck in his deck (the row's `start.bossDeckAdd` must
not reach a retail plan: `RetailRun.BuildPlan` clears `BossDeckAdd` from the copied start when the encounter has a
`bossDecks` entry, pinned by RG2); Infinite Toki's wiki list with Alternate Timeline GILA_BOSS_48t and Enhance-a-matic
GILA_903, both as `admissionLifts` scope boss (source: owner 2026-12-04 "build the previously rejected encounters").
Face Collector keeps the mirror deck (no entry).

- [ ] **Step 1: Write the failing checks.**
  - RG2: every `bossDecks` entry has a source, only implemented engine cards, 10 to 60 cards, passes `FabledRules.DeckErrors`
    and is admitted for a boss (`DungeonRunAdmission.Classify(card, id, AdmitScope.Boss, null, true).Admitted`) or lifted.
    Sizes: Mangy Wolf 10, Gobbles 12, Chupacabran 20 with 2 Vampiric Fangs, Gnomenapper 32, Shudderwock 31, Experiment 3C
    45 with NEW1_030; Grubb's plan has no GILA_BOSS_23t; Infinite Toki's deck holds GILA_BOSS_48t and GILA_903.
  - RG2 pins the SHA-256 of `encounters-v1.json`, `buckets.json` and `loot-v1.json` at the branch base.
  - Engine-proof: Bandage plays its client text; Enhance-a-matic cast by the boss adds one spell of each class the engine
    lists (`EnhanceAMaticClasses`) to the boss's hand; each of the nine drops played by the run player in a scripted game
    resolves its client text for that side without a fault.
- [ ] **Step 2: Run** `hrun python3 tests/run.py --suite engine-proof` and the c-retail-gil build and run. Expect the new
  checks to fail.
- [ ] **Step 3: Write the decks and the lifts; script Bandage; fix any drop script that reads the boss seat.** A card the
  engine lacks for a deck follows tools/README.md "Adding cards to a shipped meta" (next wave, behind `WaveGate`); research
  expects none.
- [ ] **Step 4: Run** engine-proof, the c-retail-gil build and run, and `hrun bash verify/bin/runs.sh 1 only
  p9/c-sched-9 p8f01/c-enc-model && bash verify/bin/same.sh only p9/c-sched-9 p8f01/c-enc-model`. Expect pass and the
  same lines as at the branch base (those two entries already drift from the baseline: compare with a base run, HANDOFF
  3.8).
- [ ] **Step 5: Commit** `feat(adventures): Monster Hunt wiki boss decks, Infinite Toki's restored cards, Bandage`.

### Task 4: Temporal Loop and Toki's hero card (E1)

**Files:**
- Create: `engine/SabberStoneCore/src/Model/TurnLoop/Game.TurnLoop.cs`
- Modify: `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunMonsterHunt.cs` (GILA_900p power),
  `DungeonRunEncounters.F01.cs` (GILA_900h2 next to GILA_500h4: `EncounterRules.PlayHunterCard(..., 3, stack)`),
  `DungeonRunDeferrals.cs` (GILA_900p leaves `DeferredToPhase9Ids`)
- Modify: `plugin/NativeMatch.cs` (the `GAME_RESET` reader around :5449 accepts a turn-loop payload as it accepts Rewind's)
- Modify: `tools/restoration-ledger/curation.json` if its GILA_900p/GILA_900h2 rows are hand-curated; regenerate
  `docs/design/restoration-ledger.*` with the tool (diff limited to those rows)
- Test: `tests/engine-proof/MonsterHuntRetailProof.cs` (TL1-TL8), `tests/transport-invariants/TemporalLoopTransportProof.cs`
  (modelled on `RewindTransportProof.cs`)

**Interfaces:**
- `Game`: `internal byte[] TurnLoopBaseline` (taken by `SaveSnapshot()` at the point after the current player's
  turn-start draw, only when that player's hero power or a hero card in hand or deck has power GILA_900p; immutable, shared
  by clones); `internal void RestoreTurnLoop(Controller c, IPlayable source)`.
- `RestoreTurnLoop`: restores through `RestoreRewindBaseline` (keeps id and decision counters monotonic, run config, encounter
  and match ends); reseeds `Random` with `StableSeed`-style derivation of (game seed, turn, loop count) where the loop count
  is a counter carried across the restore; sets the restored hero power as used this turn; writes a `GAME_RESET` block
  (source = the power) as `RewindRules` does (`RewindRules.cs:156`).
- Bots: the fair AI and the boss policy never choose GILA_900p (its worth function returns false); documented, as only the
  run player holds it.

- [ ] **Step 1: Write the failing proofs.** TL1 restore equals the baseline (both boards, hands, deck order, Mana, Health,
  Armor, Secrets, attack counts) after a turn with plays, attacks and a Secret; TL2 the turn's drawn card is the same card;
  TL3 a random effect replayed after the loop can differ (seeds 1-20, at least one differs) and the same seed gives the
  same result; TL4 a second press that turn is not playable; TL5 the next turn takes a new baseline; TL6 an end-of-turn
  effect does not fire on the restore; TL7 a clone taken mid-turn restores identically; TL8 Toki's hero card GILA_900h2:
  passive Discover, then 3 damage to all minions, +5 Armor, power becomes GILA_900p, 12 cards shuffled in. Transport proof:
  the reset history is one `GAME_RESET` block the client model replays to the restored state, entity ids never reused.
- [ ] **Step 2: Run** `hrun python3 tests/run.py --suite engine-proof` and `--suite transport-invariants`. Expect failures.
- [ ] **Step 3: Implement** the baseline, the restore, the power, the hero card, the NativeMatch payload, the deferral list
  and the ledger.
- [ ] **Step 4: Run** engine-proof, transport-invariants, `native-match-logic`, `goldens`, and the c-retail-gil build and
  run (RG1's pinned validator errors now empty). Expect pass; goldens unchanged. Then `hrun bash verify/bin/runs.sh 1 only
  p8f23/c-enc-23 p8f01/c-enc-model p6f15/c-treasures-F4 audit-verify/c-deferrals audit-verify/c-admission
  audit-verify/c-catalog audit-verify/c-runlayer` (the entries naming GILA_900p) and compare with a base run: the
  only new lines are GILA_900p/GILA_900h2 admission or deferral lines; list them for Open O7.
- [ ] **Step 5: Commit** `feat(engine): Temporal Loop restarts the turn, Toki's hero card (Monster Hunt)`.

[LIVE] The client's rendering of the restored board after a Temporal Loop (live item 6); a real mouse drag of GILA_900h2
(R7 in the client-tier `native-match` suite and the drag, AGENTS.md; live item 9).

### Task 5: Run-level restarts in the retail run (E7)

Needs Open O1 ruled before Step 3 writes `restarts` into `gil-v1.json`; until then Steps 1-4 run on an in-memory data copy.

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs`, `data/retail-adventures/gil-v1.json` (`restarts`)
- Test: c-retail-gil guard `RG3` (items 20-26)

**Interfaces:**
- `RetailRunState` appends `[XmlAttribute] int RestartIndex`, `[XmlAttribute] string RestartSources`, `[XmlAttribute] int
  CarriedDamage`, each with `ShouldSerialize*` false at its default (a LOOT save keeps its bytes).
- `BuildPlan`: `plan.Restarts` gets `RunMatchEnds.Rewind` while `Passives` holds GILA_911, and
  `RunMatchEnds.AlternateTimeline` while the boss deck holds GILA_BOSS_48t and its uses this fight are below
  `Data.Restarts.AlternateTimelinePerFight`; `PlayerHeroHealth = HeroHealth(s) - CarriedDamage`.
- `MatchSeed(s)` is unchanged when `RestartIndex == 0`, else `StableSeed.Derive(s.Seed, MatchStream, Round(s), RestartIndex)`.
- `RecordOutcome` with `end.Restarted`: Rewind removes GILA_911 from `Passives`, `CarriedDamage = 0`; Alternate Timeline
  sets `CarriedDamage = end.PlayerHeroDamage`; both `RestartIndex++`, append the source, phase PreMatch. A restart the plan
  did not allow is a loss with a note (as `DungeonRun.RecordRestart`). A win, loss or new round clears the three fields.

- [ ] **Step 1: Write the failing checks** RG3.20-RG3.26: the cases above; a store round trip of a run mid-restart; a LOOT
  run's saved XML has no new attribute.
- [ ] **Step 2: Run** the c-retail-gil build. Expect a compile failure.
- [ ] **Step 3: Implement**, and write `restarts` with the owner's O1 value and source.
- [ ] **Step 4: Run** c-retail-gil and c-retail-loot (`same.sh only adv/c-retail-loot`: 0 lines).
- [ ] **Step 5: Commit** `feat(adventures): Rewind and Alternate Timeline restage a retail fight`.

[LIVE] Restaging after a restart goes through the HUB like every retail fight (live item 7).

## Chunk 3: Run logic and the Final Challenge (one agent; Tasks 6-9)

### Task 6: Shared run behaviour (I1, M5, M7)

First check `git log --oneline $W..wip/dr-followup` and whether its work is merged into `$W`. If it is, use its flag and
key names here and only add the GIL checks; if not, build the forms below, and the second branch to land adopts the
other's names (Task 13 notes which).

**Files:**
- Modify: `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunSetup.cs` (`RunMatchPlan.NoCoin`, default false, into
  the game config), the engine's opening (the second player gets no Coin when set)
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs` (`BuildPlan` sets `NoCoin` when `Data.RunRules.Coin == "none"`;
  `internal string Unbuildable(RetailRunState s)` returns null or the reason: a boss, card, power or treasure the data or
  engine no longer knows, or a `BuildPlan` that throws)
- Modify: `plugin/RetailAdventureRuntime.cs` (on record load, a run with a reason and `unbuildableRun == "trash"` is
  deleted and logged; "block" keeps today's refusal)
- Test: c-retail-gil guard `RG4`

- [ ] **Step 1: Write the failing checks.** RG4.1 a GIL plan has `NoCoin` true, a LOOT plan false; RG4.2 an engine game
  with `NoCoin` deals no Coin and the player starts; RG4.3 without it the opening is today's (c-retail-loot unchanged);
  RG4.4 a GIL run naming `gila_99_none` gives a reason and is trashed by the runtime rule (`RetailDriverRules.OnUnbuildable
  (string rule)` returns "trash" or "block"); RG4.5 no loss, crown or count is recorded for it; RG4.6 the LOOT record in the
  same save is untouched; RG4.7 no two GIL encounters share a boss (their hero cards' base ids differ), so M7 needs no GIL
  data.
- [ ] **Step 2-4: Run, implement, run** c-retail-gil, c-retail-loot (0 differing lines) and `hrun python3 tests/run.py
  --suite goldens`.
- [ ] **Step 5: Commit** `feat(adventures): no Coin and trashed unbuildable runs for Monster Hunt (shared rules)`.

[LIVE] The client mulligan with no Coin while HANDLE_COIN is on (live item 5).

### Task 7: Monster Hunt run rules and progress

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailRun.cs`, `plugin/DungeonRun/Retail/RetailProgress.cs`
- Test: c-retail-gil guard `RG3` (items 1-19)

**Interfaces:**
- `NewRun` draws round r from `PoolFor(round, cls)`.
- `OpenOffers`: when `Data.BossDrops` has the beaten boss and a loot pick opens, the last of the three loot offers becomes
  `RetailBundle { Title = null, Cards = [drop card] }` (the Open O2 reading; `IsDrop` true when `Title == null`); the drop is
  not offered when the run already holds the card. `PickLoot` on it adds the card once.
- Treasure `classes` restriction already applies; hunter entries are offered only to their class.
- `RetailProgressRules.RecordRunEnd` grants no card back for condition final-challenge-won (only Task 8's rule does).

- [ ] **Step 1: Write the failing checks (RG3.1-RG3.19).** `NewRun` per class: starter in order, hero and power, 8 distinct
  bosses, round 8 in nemesis plus five, never another hunter's nemesis (seeds 1-200), the draw uniform enough that each of
  the six round-8 candidates appears for some seed in 1-200; `HeroHealth` 10..45 for Wins 0..7; boss Health printed
  (nemeses 75/60/50/60); `BossManaBonus` 2 only in round 8; a Tess run is never offered a Darius, Shaw or Toki entry (seeds
  1-50, every pick); RG3.12 a win over Sazzmi in round 3 gives loot offer 3 = [GILA_BOSS_29t]; RG3.13 a restart before the
  pick shows the same offers; RG3.14 picking it adds GILA_BOSS_29t once; RG3.15 a round-8 boss with a drop opens nothing;
  tie, loss, concede follow the data (loss); a won run gives one crown for the class and RunWins 1; `BuildPlan` fields as DR
  RL3 with Health 10 and `PlayerHeroPowerId` the hunter's power; a Darius plan's game starts with two Cannons at the edges.
- [ ] **Step 2-4: Run, implement, run** c-retail-gil and c-retail-loot (0 differing lines).
- [ ] **Step 5: Commit** `feat(adventures): Monster Hunt run rules (hunters, nemeses, boss drops, crowns)`.

### Task 8: The Final Challenge (E5)

**Files:**
- Create: `plugin/DungeonRun/Retail/RetailFinalChallenge.cs`
- Modify: `engine/SabberStoneCore/src/CardSets/DungeonRun/DungeonRunSetup.cs` (`RunMatchPlan.PlayerOpeningPassives`,
  default empty) and the encounter start (`EncounterRules.cs:239` region): at the start of the player's first turn, after
  the draw, a Discover over those passives attaches the pick with `EncounterRules.AttachPassive` (Open O6 reading)
- Modify: `plugin/DungeonRun/Retail/RetailProgress.cs` (`RecordFinalChallengeEnd`)
- Test: c-retail-gil guard `RG5`; engine-proof FC1-FC5

**Interfaces:**
- `internal sealed class RetailFinalChallenge`, built by `RetailFinalChallenge(RetailRun run)` (reads `run.Data.FinalChallenge`):
  - `bool GateMet(RetailProgress runProgress)`: RunWins > 0 for every class of the data;
  - `RetailRunState NewAttempt(long seed)`: Adventure GIL, Class HUNTER, Hero `GILA_400h`, Power `GILA_400p`, Deck Shaw's 12,
    Bosses [gila_61_hagatha], PreMatch;
  - `RunMatchPlan BuildPlan(RetailRunState s)`: Health 20; `ApplyBossFields(boss, plan, BossDeckOf(boss), null, true,
    "GILA_400h")`, then `PlayerHeroCards` replaced by the data's three; `PlayerOpeningPassives` Shaw's three; `NoCoin` per
    `runRules`; `BossStartManaBonus` the data's;
  - `void RecordOutcome(RetailRunState s, DungeonRunOutcome o, RunMatchResult r, RunMatchEnd e)`: Win -> Won, anything else
    but Fault -> Lost (Open O3: the next Play starts a fresh attempt), Fault -> PreMatch.
- `RetailProgressRules.RecordFinalChallengeEnd(RetailAdventureData d, RetailProgress fc, bool won)` returns the card-back
  grant once (`CardBackGranted`), then none. The mode-6 record is `save.For("GIL", 6)`.

- [ ] **Step 1: Write the failing checks.** RG5.1 the gate: three hunters won false, four true, `EntryOpen` with the switch
  true, the switch changes no field; RG5.2 the plan: Shaw hero and power, Health 20, 12 cards, three hero cards in the
  order Toki, Darius, Tess with 12 cards and 3 passives each, no `SkipFor` loss; RG5.3 Hagatha turn-1 Mana equals a round-8
  run boss's (2 extra, not 4); RG5.4 a win grants 131 once, a second win nothing, a mode-5 run end never; RG5.5 a loss
  leaves the gate and progress as they were. Engine-proof FC1 Shaw's first turn offers Crystal Gem, Lunar Signet, First Aid
  Kit and attaches the pick; FC2 each hero card: passive first, then its AoE (3/5/8), +5 Armor, power change, 12 cards
  shuffled; FC3 Toki's card gives Temporal Loop at once, and pressing it that turn restores the turn's start (Shaw again, the card
  back in hand: Q5 read literally, Open O8); FC4 Hagatha's Bewitch adds a Shaman spell after
  she plays a minion; FC5 a combined-mode Hagatha plan (no opening passives, two hero cards) behaves as before (c-enc-engine's
  Hagatha checks unchanged).
- [ ] **Step 2-4: Run, implement, run** engine-proof, c-retail-gil, `hrun bash verify/bin/runs.sh 1 only p8f01/c-enc-engine
  p8f01/c-enc-model p9/c-rules-9` compared with a base run (no new line), goldens.
- [ ] **Step 5: Commit** `feat(adventures): Monster Hunt Final Challenge against Hagatha`.

[LIVE] Hero cards dragged from hand (R7 and a real drag; live item 9); the passive Discover at Shaw's first turn (live item 8).

### Task 9: Whole runs and the Final Challenge with the fair AI

**Files:**
- Create: `verify/suites/adv/c-retail-gil-run/RetailGilRun.csproj` (RetailLootRun.csproj's items; links, not copies),
  `verify/suites/adv/c-retail-gil-run/Program.cs`
- Modify: `verify/lib/suites.sh` (`BUILD_LIST` only)

- [ ] **Step 1: Write the harness** as c-retail-loot-run: `MODE=runs N` per hunter (offer 0, then the next offer in turn;
  the run player never presses Temporal Loop), `MODE=decks` (every `bossDecks` boss and every pool boss against each
  starter once), `MODE=final N` (the Final Challenge, the run player playing a hero card when it can). Final line
  `RETAIL_RUN faults=<n> fallbacks=<n> failed=<n>`.
- [ ] **Step 2: Run** the build, then `MODE=runs N=1`, `MODE=decks`, `MODE=final N=3` from its folder. Expect
  `faults=0 fallbacks=0 failed=0`, Health per fight following 10 +5, at least one run past round 3.
- [ ] **Step 3: Commit** `test(adventures): whole retail Monster Hunt runs and the Final Challenge with the fair AI`.

## Chunk 4: The driver (one agent; Tasks 10-12)

### Task 10: GIL client map

**Files:**
- Create: `docs/superpowers/specs/2026-12-05-monster-hunt-retail-client-map.md` (decompiled sources stay in `$S/mh/dec/`,
  from `$S/dr/dec/` plus what is missing, with `$S/spike/tools/ilspycmd`)

- [ ] **Step 1: Write the map**, each fact a member signature with its IL offsets, as the LOOT map:
  - §A the chooser's Witchwood entry and its two modes (1159 and 1162: sub-buttons, lock text, the calls on choose);
  - §B the no-run flow for 1159: `GuestHeroesExistForCurrentAdventure` -> ADVENTURER_PICKER, the picker type, its Choose
    member and how it names the guest hero, whether `HERO_CARD_DB_ID` 817 or `PLAYER_SELECTED_HERO_CLASS` carries it;
  - §C run end and the 1159 banner; §D crowns per hunter (the RUN_WINS/BOSS_WINS subkeys of Rogue, Warrior, Hunter, Mage
    in key 31) and `HasCompletedAdventureWithAllClasses` with guest heroes (the Hagatha sign, `prefabShownOnComplete`);
  - §E a one-card loot offer (a drop) in `LOOT_OPTION_*`: what the playmat shows with no title card;
  - §F mode 6 on keys 31/43: subscene 7's type, what it reads, `DisplayHeroWinsPerChapter`, how mission 349's lock reads
    wing 1650 progress (AdventureProgressMgr, not a save key) and where the driver can answer it;
  - §G `Card_DungeonCrawl_Boss_Gil` and card back 131; §H the client's handling of a `GAME_RESET` whose source is a hero
    power; §I needs no key answers (owner flags).
- [ ] **Step 2: Commit** `docs(adventures): client map for the retail Monster Hunt driver`.

### Task 11: GIL save-key projection and driver decisions

**Files:**
- Modify: `plugin/DungeonRun/Retail/RetailKeys.cs`
- Test: c-retail-gil guard `RG6`

**Interfaces:**
- `RetailKeys.Server(rules, run, progress, dbId)` unchanged in signature; for GIL it adds what GIL map §B and §D name
  (`HERO_CARD_DB_ID` of the hunter when the map says so, the hunter's power, per-class crowns of the four classes).
- `RetailKeys.FinalChallenge(RetailFinalChallenge fc, RetailRunState attempt, RetailProgress fcProgress, RetailProgress
  runProgress, Func<string, long> dbId)` projects mode 6 on the same keys per GIL map §F, with no run deck or picks.
- `RetailDriverRules.EntrySubscene(string adventure, int mode, RetailRunState run)` per LOOT map §B and GIL map §B/§F (the
  old one-argument form stays for LOOT); `int WingProgress(bool gateMet, bool fcWon)` = 0, 1 or 2 (GIL map §F);
  `KeepServerWrite` adds the guest-hero choice subkey if GIL map §B names one.

- [ ] **Step 1: Write the failing checks.** RG6.1-RG6.6 an active Tess run at Wins 2 with a drop offer: the keys of GIL map
  §B-§E with the values from the data; RG6.7 a mode-6 projection holds no `DECK_CARD_LIST` and no option keys; RG6.8 a
  mode-5 projection holds no mode-6 key; RG6.9 `WingProgress` table; RG6.10 every LOOT case of RL5 still passes (c-retail-loot
  0 differing lines).
- [ ] **Step 2-4: Run, implement, run.**
- [ ] **Step 5: Commit** `feat(adventures): Monster Hunt save-key projection and driver decisions`.

### Task 12: Runtime, driver and chooser for GIL

**Files:**
- Modify: `plugin/RetailAdventureRuntime.cs` (`["GIL"] = "SoloStone.Retail.gil-v1.json"`; the mode-6 record and
  `StartFight` for mode 6 through `RetailFinalChallenge`; on a Final Challenge win, `Profile.GrantAdventureCardBack("GIL",
  "monster-hunter", 131)`; validator errors and card backs 131 make GIL unavailable with reasons)
- Modify: `plugin/NativeAdventureDriver.cs`: `Refusal` accepts the data's mode 5 or its `finalChallenge.ModeId` with the
  matching row; the adventurer picker's Choose hook (GIL map §B) calls `NewRun` with the hunter's class **[LIVE]**; the
  mode-6 session and Play **[LIVE]**; the wing 1650 progress answer while a GIL session is on its path **[LIVE]**; the
  boss card prefab and card back come from the client row **[LIVE]**; the Temporal Loop reset needs no driver code.
- Modify: `plugin/NativeAdventureChooser.cs` (Witchwood listed when `Rules("GIL") != null`; the Final Challenge button's lock
  follows `RetailProgressRules.EntryOpen(fc.GateMet(...), UnlockEverything)` **[LIVE]**)
- Modify: `plugin/OfflineProbe.csproj` (embed, Task 2 already)

- [ ] **Step 1: Implement** per GIL map §A-§I, each hook in its session gate with the try/catch rule.
- [ ] **Step 2: Run** `hrun bash $S/dr/plugin-check.sh $W`. Expect 0 errors, 76 warnings, Mono guard PASS. Run `hrun python3
  tests/run.py --suite native-bindings-logic`. Expect pass.
- [ ] **Step 3: Commit** `feat(adventures): retail Monster Hunt and its Final Challenge on the shared driver`.

## Task 13: Close-out (the orchestrator, after the four chunks)

- [ ] **Step 1: Full suites, once**, logs in `$S/mh/final-*.log`: `python3 tests/run.py --ci`; `bash
  verify/bin/build-all.sh`; `bash verify/bin/runs.sh 1 all` and `bash verify/bin/same.sh` (every entry equal to the
  base's output except the lines listed for Open O7); `bash verify/bin/bp.sh` for the GIL modes (enc01, the families 10-12,
  15 and 23); Task 9's harness with `N=3`; `bash $S/dr/plugin-check.sh $W`; the release scan of AGENTS.md. Ask the owner
  before the hours-long `final.sh` set.
- [ ] **Step 2: One review** of the branch diff with superpowers:requesting-code-review on the most capable model, against
  the spec, the rulings, the Global Constraints and the Review Focus.
- [ ] **Step 3: One fix batch**; rerun only the checks the fixes touch; commit `fix(adventures): review findings`.
- [ ] **Step 4: Handoff** section 3.9 "Retail Monster Hunt" in HANDOFF.md: open items, provisional entries, the O7 lines,
  which of the shared-behaviour names the DR follow-up uses, the client-tier suites not run here (native-match with R7,
  native-bindings, engine-proof-client), known deviations (the HUB hop, Back to the HUB).
- [ ] **Step 5: Push** `feat/retail-monster-hunt` to the private repository; copy the two DLLs to `$S/mh/live/` and write
  `$S/mh/how-to-test.md` from the list below.

## Owner's live-test steps

`SoloStone.exe dev-update <folder>` with `SoloStone.Plugin.dll` and `SabberStoneCore.dll` from the Installer build; start
with `UnlockEverything` off; send back every `RETAIL_ADVENTURE` line. On a PC with the client also run `python
tests/run.py --client <Hearthstone folder>` (native-match R7, native-bindings, engine-proof-client).

1. Modes -> Solo Adventures lists The Witchwood with Monster Hunt open and Final Challenge locked; Back and Escape return to
   the HUB; Dungeon Run still works as before.
2. Monster Hunt with no run: the playmat, then the adventurer picker with four hunters (no class tray); Choose starts a
   run with that hunter's portrait, power and 10 cards.
3. Play: a local match against round 1's boss (Health 10, the Gil boss card frame, card back 131); the playmat returns
   with the next boss and Health +5.
4. Picks: passives after 1 and 5, treasures after 3 and 7, loot every round; only that hunter's items; after Sazzmi,
   Wharrgarbl, Damph or Grubb, a one-card drop offer shows and lands in the deck once.
5. Opening: the player always goes first and nobody holds The Coin; the mulligan shows no Coin.
6. Toki: Temporal Loop after playing cards and attacking restores the turn's start with the same drawn card; a random card
   can roll differently; a second press is refused; no visual leftovers.
7. Rewind (Toki passive): dying restarts the fight once at full round Health; Infinite Toki's Alternate Timeline restarts
   with your Health kept.
8. Round 8: your hunter's nemesis or one of the five shared bosses, with 2 extra Mana; a won run gives the hunter's crown.
9. After all four hunters' wins: the Hagatha sign; Final Challenge opens as Shaw with 20 Health, a passive choice on turn
   1, three hero cards in hand; drag each hero card: passive choice, AoE, +5 Armor, new power, 12 cards.
10. Beat Hagatha: the Monster Hunter card back popup once; a second win grants nothing; a loss lets you retry.
11. A restart mid-run (playmat, open offer, mid-match): same round, boss, deck, Health and offers.
12. Fan-made modes still opens the combined picker; `dungeon-run.xml` is untouched by retail play.

## Open

- O1 Alternate Timeline: how many times may Infinite Toki restart one fight (her new game holds the card again)? No source.
  Blocks Task 5 Step 3 (`restarts.alternateTimelinePerFight`) and fights against her.
- O2 Boss drop reading of Q4: the plan offers the drop as the last of the three loot offers after that win (every
  non-final round has a loot pick); confirm, or name the treasure/passive pick after rounds 1, 3, 5 and 7 instead.
  Provisional in the data; the client's display of a one-card offer is live item 4.
- O3 Final Challenge after a loss: the next Play starts a fresh attempt (no source states a limit). Confirm.
- O4 Loot weighting: the DR Q8 reading (crate weight 1 + distinct pool cards already in the deck) applied to Monster Hunt
  (Q10 "as DR Q8"); still provisional for both adventures.
- O5 Darius's hero card in the Final Challenge: the plan adds no Cannons when it is played (no source says it does).
- O6 Shaw's passive choice in the Final Challenge happens at the start of his first turn, after the draw (W-HAG "on the
  first turn of each hero"); the exact moment is not sourced.
- O7 Verify entries whose output changes only because GILA_900p, GILA_900h2 or GILA_506t became scripted (admission,
  deferral and ledger lines): re-record their baselines? Owner's yes needed; Task 13 lists the lines.
- O8 Consequence of Q5 to confirm: Temporal Loop pressed on the turn Toki's hero card was played in the Final Challenge
  restores the turn's start, which undoes the hero card (the plan's literal reading, FC3); or is the power usable only
  from her next turn?
