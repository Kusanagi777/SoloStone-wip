# Wild format and the older expansions: implementation plan (W0, W1, then one procedure per wave)

> **For agentic workers:** use superpowers:executing-plans. The owner works lean: **one agent per chunk**, narrow checks
> while working, no per-task review. Full suites, one review and one fix batch happen only in each wave's close-out task
> (Task W0.9, Task W1.5, procedure step P6). The chunk table says which chunks may run at the same time. Steps use
> checkbox (`- [ ]`) syntax.

**Goal:** add a real Wild format beside an unchanged Standard. Older sets then open one wave at a time: their cards
become ownable, craftable and Wild-legal, and a set that had a retail pack is sold and opened as that pack. Each set opens
only after its own exposure test passes.

**Architecture:**
- **One data file.** `data/formats/wild-v1.json` lists every planned set in release order, with its pack flag, wave,
  `opened` flag, exclusions (each with a source) and, once opened, its pinned pack-pool hash.
- **The engine reads it.** It is embedded in the engine, and the closed-schema reader `WildFormat` lives in the
  non-snapshot namespace `SabberStoneCore.Model.RandomPools`.
- **Engine rules.** The engine owns Wild legality and the Wild random pool:
  - Wild pool = Standard + the Wild-legal cards outside Standard.
  - Members for the Wild-only cards are built from engine cards.
  - Standard pool keys and results stay byte-identical.
- **Plugin.** The plugin reads the engine's answers for:
  - ownership (the ledger universe), crafting and deck validation per format;
  - Wild pack types and their pools, derived at runtime and hash-pinned per opened set;
  - the format picker, the Wild queue and a separate Wild rank.
- **Boosters.** Booster ids are resolved at runtime from the player's own client (`GameDbf.Booster`). Nothing is
  committed. A pack whose booster or store art is missing is left out with a log line.

**Tech stack:**
- C#: the netstandard2.1 / net10 engine, the net48 plugin, and the net10 tests and verify suites.
- Harmony patches by reflection.
- JSON data: MiniJSON in the plugin and a closed-schema reader in the engine.

**Spec:** `docs/superpowers/specs/2026-12-07-wild-format-and-old-expansions-design.md`, approved by the owner on
2026-12-07 with C1-C8 and the O2 answer: a set whose booster or store art the client lacks is craft only for now.
- **Recon** (file:line facts this plan relies on):
  `$S/allsets/recon.md` (per-set counts, wave cards, pack and ownership paths) and `$S/allsets/sets.json`.
- **Binding rules:** `AGENTS.md`, `docs/TESTING.md` (goldens and re-record rules), `HANDOFF.md` §4-6 (verify, parallel
  lanes, standing rules).

## Global Constraints

### Paths, branch and commits
- `S=/tmp/claude-0/-home-user-SoloStone-wip/17cd0c92-5ca0-5f23-99aa-03b6556206e0/scratchpad`. Logs go to `$S/wild/*.log`
  and are read only when something fails.
- **Branches.** `W` = the execution worktree on branch `feature/wild`, created from `wip/wild` at this plan's commit.
  - A chunk that runs in parallel gets its own worktree and branch, `feature/wild-<chunk>`, made from `feature/wild`.
    The close-out merges it with `git merge --no-ff`.
  - Two engine or plugin builds never run at once in one worktree (HANDOFF §5).
- **Harness lock.** `hrun <cmd>` means `HRUN_WAIT=86400 bash $S/hrun.sh <cmd>`. Every build, suite and harness runs
  through it.
  - `A=$S/wild/art` is the `--artifacts` folder.
  - The engine-proof program is then `$A/build/bin/EngineProof/release/EngineProof.dll`.
- **Pushing.** No chunk pushes. Nothing is ever force-pushed, and `--no-verify` is never used.
- **Commits.** Every commit ends with exactly these two trailer lines and names no model anywhere else:
  ```
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01A6qc8SzXiLmfi7XzK8BxBs
  ```
  Commit with an explicit pathspec, never `git add -A`.
- **Files.** LF line endings, no BOM. Never delete a directory.
- **Scan.** Before each close-out's last commit, run the release scan of AGENTS.md.

### Hard rules (spec "Anti-goals" and "Constraints")
- **No client data in the repository.**
  - No booster id, DBF row, art name or anything read from a client is committed.
  - Booster ids are resolved at runtime from `GameDbf.Booster` and only logged.
  - `data/packs/eligibility-v1.json`, its `ManifestHash` (`7ce9533f…0611`) and `boosters` stay untouched (O1 stays open).
- **Standard is byte-identical.** Nothing in its pool, packs, decks, NPCs, goldens or match behaviour may change:
  - `OfflinePoolCatalog.xml` is unchanged;
  - `FairPackRules.PackTypes`, `STANDARD`'s pool and `tests/fair-packs/golden-v*.json` are unchanged;
  - `LocalShop.StandardCollectionCards`, the five files in `tests/goldens/` and `MatchRandomPool` for
    `GenerationFormat.Standard` are unchanged;
  - `data/shop/catalog-v1.json` keeps its 6 pack products.
- **The adventures do not change.** Dungeon Run, Monster Hunt, Rumble Run, the Heist, Tombs and the combined mode keep
  their behaviour.
  - They keep the frozen legacy lists (`RunPoolsLegacy`, `WaveGate`).
  - The `AddedCards` exclusions stay in force in `DungeonRunBuild`, `DungeonRunValidator`, `DungeonRunAdmission`,
    `LocalClassRewards`, `LocalDecks` sideboards and `Cards.cs:141-153` (the DH/DK lists).
  - Opening a set lifts its wave cards only for Wild legality, collection, crafting, Wild packs and the Wild pool (C8).
  - The one known exception is the two owner-ordered card fixes, UNG_061 and LOOT_051. They also change those cards in
    adventure decks, and their moved lines are listed, never re-recorded (Open X2).
- **No re-record without the owner's yes.** No golden, verify baseline, bosspilot record, pinned hash or count may be
  re-recorded.
  - A line that moves goes on the wave's moved-lines list in its close-out and waits.
  - Changing a proof's *assertion* because the spec changed what it asserts (named in a task below) is not a re-record.
  - Changing a pinned *value* (a hash, a count, a digest) is a re-record.
- **No new type in a snapshot-discovered namespace.** `SnapshotSchema` discovers `SabberStoneCore.Model` and others, so
  new engine types go in `SabberStoneCore.Model.RandomPools` (where `MatchRandomPool` already lives). The randplay
  `fingerprint=` line must stay unchanged.
- **Unsourced retail behaviour.** It is an owner question in "Open", never a guess. A task that meets one stops that
  item, adds it to "Open" and goes on with the rest.
- **Money and servers.** No money, no servers (AGENTS.md). Gold and packs are the offline economy only (C5: no economy
  change; craft-only cards are paid with existing dust).

### Values pinned by the spec
- **Sets that never open** (D4): `CORE_HIDDEN` (set id 1810) and `VANILLA` (set id 1646). They are in no format and no
  pack, and are not ownable.
- **Craft-only sets** (D2): `NAXX` 12, `BRM` 14, `LOE` 20, `KARA` 23, `DEMON_HUNTER_INITIATE` 1463, `PATH_OF_ARTHAS`
  1869 and `YEAR_OF_THE_DRAGON` 1403 all have `pack: false`.
  - The O2 answer: a set whose booster or store art the client lacks is also craft only, at runtime, without a data
    change.
- **Wild legality** (C1): a card is Wild-legal when it is collectible and implemented, and either it is in today's
  Standard (`OfflinePoolPolicy.IsStandard`), or its set is always Wild or an opened set. "Always Wild" means `CORE` 2
  (Basic), `EXPERT1` 3, `HOF` 4 and `LEGACY` 1635.
  - A card is never Wild-legal if `AddedCards.Contains(id)` holds while its set is not opened.
  - Nor if it is on the `neverWild` list, which starts as the five quarantined ids of `LocalCardCatalog.QuarantinedIds`,
    reasons copied.
  - Nor if its set is ignored (D4).
- **Packs** (G3, C6):
  - 5 cards; slot 1 Rare or better; Legendary pity at 40 packs and within the first 10; Epic pity at 10; duplicate
    protection. These are today's `FairPackRules.Generate`, rule version 2, unchanged.
  - Pool = the set's collectible cards, minus FREE rarity, its exclusions, `neverWild` and any wave card the set does not
    lift.
  - `FairPackRules.Pool` must accept it: COMMON/RARE/EPIC at least 3 each, LEGENDARY at least 5.
  - Price `LocalEconomy.PackPrice` (100 gold), quantity 1-50, one shop product per opened pack set, in release order.
- **Pack-pool pin.** An opened pack set's pool hash is pinned in `wild-v1.json` (`packPoolSha256`). Once opened it never
  changes, because a pending pack is re-generated from its seed. A correction needs a new pack-rule version.
- **Wild opponents** (spec, flagged): today's NPC decks. **Wild rank** (spec, flagged): its own ladder state.
- **Wild queue** (C7): Ranked and Casual, as Standard has.
  - SoloStone has no Standard practice queue, so there is no Wild practice queue either (concern 3).
  - Quests, achievements and match gold count Wild matches as they count Standard ones.

## Review Focus

These are the five input classes most likely to bite a player and that no task's own tests would otherwise reach. Each
has its test in the task named.
1. **A save that holds packs of a Wild set that cannot be opened now.** The set was closed again after a failed live
   check (C3), or this client did not resolve its booster. The profile must load, and the packs stay counted. They are
   not shown or opened, and nothing throws. Once the set is open again they open normally. Test in Task W0.4
   (`WildPacksSurviveClosedSet`).
2. **Standard does not move by one byte.**
   - The Standard random pool, pack pools, ledger and craftable ids are the same lists as before W0.
   - A Standard deck refuses a Wild card.
   - A Wild deck is refused by the Standard ranked queue, while a Standard deck plays in the Wild queue.
   Tests in Task W0.1 (`StandardPoolUnchanged`), W0.3 (`StandardLedgerUnchanged`) and W0.6 (`QueueFormatRules`).
3. **Booster rows that do not fit.** For example:
   - the client maps a set to a booster id that an existing pack type already uses (LEGACY = 1 or a Standard set's id);
   - two sets map to one booster;
   - a row exists with an empty `StorePrefab`.
   Each such pack is left out with its reason, and every other tile still shows. Test in Task W0.5 (`ResolveEdgeRows`).
4. **A Wild match saved while a Discover or Choose is open, and loaded back.** The same options come back, the pool is
   the Wild one, and the game continues to the same end. Tests in Task W0.1 (`WildSnapshotMidDiscover`) and in every
   exposure run (Task W0.8).
5. **A deck switched between formats in the client.** A Standard deck converted to Wild, and a Wild deck holding Wild
   cards converted back to Standard. The saved `Format` follows the client, and the Standard queue refuses the second
   deck with the Wild-card reason. Test in Task W0.6 (`DeckFormatFollowsClient`).

---

## Chunks

Each chunk is one implementing agent. It runs only the narrow checks its tasks name. "Parallel with" means the chunks
touch no common file (tests included) and may run at the same time in separate worktrees.

| Chunk | Tasks | Depends on | Parallel with | Main files |
|---|---|---|---|---|
| **W0-A Engine Wild pool** | W0.1 | - | W1-F | `engine/SabberStoneCore/src/Model/{WildFormat,MatchRandomPools,OfflinePoolPolicy,OfflineCardPools}.cs`, engine csproj, `data/formats/wild-v1.json`, `tests/engine-proof/{WildFormatProof,MatchRandomPoolProof,Program}.cs` |
| **W0-B Ownership and deck legality** | W0.2, W0.3 | W0-A | W1-F, W1-G | `plugin/{LocalCardCatalog,LocalShop,LocalCrafting,LocalProfileCheats}.cs`, `NativeUIProjection.cs` (set projection only), `tests/shop`, `tests/progression` |
| **W0-C Wild packs** | W0.4 | W0-B | W1-F, W1-G | `plugin/FairPackRules.cs`, `plugin/LocalProfile.cs` (pack ledger), `plugin/LocalShop.cs` (products, pack validation), `NativeUIProjection.cs` (stacks), `tests/fair-packs`, `tests/shop` |
| **W0-D Booster resolution and shop resilience** | W0.5 | W0-C | W0-E, W0-F, W1-F, W1-G | `plugin/{BoosterResolution,NativeShop}.cs`, `tests/shop/WildBoosterTests.cs`, `tests/shop/ShopTests.csproj` |
| **W0-E Format, queue and Wild rank** | W0.6, W0.7 | W0-C | W0-D, W0-F, W1-F, W1-G | `plugin/{NativeFormatLock,NativeFormatWild,NativeDeckEditorSave,NativeDeckEditor,NativeUIProbe,NativeGameplayRank,NativeResultsUI,NativeTierRewards,ClientBridge,LocalProfileLadder,LocalLadder,NativeMatch}.cs`, `plugin/LocalProfile.cs` (deck format, ladder state, match record), `tests/ladder`, `tests/progression`, `tests/native-bindings-logic` |
| **W0-F Exposure harness and deck-rule research** | W0.8 | W0-C | W0-D, W0-E, W1-F, W1-G | `verify/suites/wild/*`, `verify/lib/suites.sh`, `verify/bin/bp.sh`, `verify/README.md` §4, `docs/superpowers/specs/2026-12-07-wild-sources.md`; only if C2 needs code: `plugin/LocalCardCatalog.cs` and `tests/shop/WildDeckRulesTests.cs` (no registration change) |
| **W0 close-out** | W0.9 | all W0 | - | merges, HANDOFF.md |
| **W1-F Card fixes** | W1.1 | - | everything up to W0.9 | `engine/SabberStoneCore/src/Actions/CardClassRules.cs`, `Wave10Rules.cs`, `Standard/Wave4M16CardsGen.cs`, `Standard/Wave4M15BCardsGen.cs`, `UngoroCardsGen.cs`, `LootapaloozaCardsGen.cs`, `tests/cards/Program.cs` |
| **W1-G W1 data and exclusion research** | W1.2 | W0-A | everything up to W0.9 except W0-A | `data/formats/wild-v1.json` (W1 exclusions only), `docs/superpowers/specs/2026-12-07-wild-sources-w1.md` |
| **W1-H Exposure and opening** | W1.3, W1.4 | W0.9, W1-F, W1-G | - | `data/formats/wild-v1.json` (`opened`, `packPoolSha256`), exposure logs |
| **W1 close-out** | W1.5 | W1-H | - | HANDOFF.md |

The order:
1. W0-A, with W1-F and W1-G alongside.
2. W0-B, then W0-C.
3. W0-D, W0-E and W0-F in parallel.
4. W0.9.
5. W1-H.
6. W1.5.

W1-G also writes `wild-v1.json`, so it waits until W0-A has created the file. W0-A, W0-B, W0-C and W0-F do not edit that
file after W0-A.

Shared-file note: W0-C and W0-E both touch `plugin/LocalProfile.cs`. That is why W0-E waits for W0-C.

---

## W0: infrastructure (C4)

After W0, every set is still closed (`opened: false`). The only visible changes are:
- the Wild format, its queue and its rank;
- Classic, Legacy and Hall of Fame cards becoming Wild-legal;
- one log line per planned pack.

The shop, the collection and Standard play stay as they are.

### Task W0.1: `wild-v1.json`, the engine's Wild legality and the Wild random pool (chunk W0-A)

**Files:**
- Create: `data/formats/wild-v1.json`, `engine/SabberStoneCore/src/Model/WildFormat.cs`,
  `tests/engine-proof/WildFormatProof.cs`.
- Modify:
  - `engine/SabberStoneCore/SabberStoneCore.csproj:48-51`: embed the file as `SabberStoneCore.Resources.WildFormatV1.json`.
  - `engine/SabberStoneCore/src/Model/OfflinePoolPolicy.cs:154-192`: a second `Member` constructor.
  - `engine/SabberStoneCore/src/Model/MatchRandomPools.cs:29-36, 108-118`.
  - `engine/SabberStoneCore/src/Model/OfflineCardPools.cs:33-60` (the scope and the cache key).
  - `engine/SabberStoneCore/src/Config/GameConfig.cs:405-410` (doc comment only).
  - `tests/engine-proof/MatchRandomPoolProof.cs:138-153`.
  - `tests/engine-proof/Program.cs:121, 488`.

**Interfaces:**
- **Produces** (all `public` unless marked; namespace `SabberStoneCore.Model.RandomPools`):
  - `static class WildFormat` with:
    - `const int SchemaVersion = 1`;
    - `string Hash` (sha256 of the LF file bytes);
    - `IReadOnlyList<WildFormat.Set> Sets` (release order);
    - `bool IsOpened(int setId)`;
    - `bool IsWildLegal(Card card)`;
    - `bool Lifts(Card card)`: an `AddedCards` card whose set is opened;
    - `IReadOnlyList<Card> SetCards(int setId)`: collectible, implemented, not `neverWild`, wave cards only when lifted
      or `ignoreOpened`. The full signature is `SetCards(int setId, bool ignoreOpened = false)`.
    - `IReadOnlyList<Card> PackCards(string setName)`: the pack pool rule of the Global Constraints, whether or not the
      set is opened;
    - `string PackPoolSha256(IEnumerable<Card> pool)`: sha256 over `id:RARITY\n` lines, ordinal by id;
    - `IReadOnlyList<OfflinePoolPolicy.Member> WildMembers(OfflinePoolManifest manifest)`: the Wild-legal cards not in
      `manifest.Standard`, ordered by dbfId and cached per manifest and `OpenedKey`;
    - `string OpenedKey`: opened set names, sorted and comma-joined;
    - `internal static void OverrideOpenedForHarness(IEnumerable<string> setNames)`: allowed once per process and only
      before the first Wild pool is built, else it throws. `InternalsVisibleTo` already lists EngineProof, HsSim and
      AiHarness.
  - Nested `sealed class WildFormat.Set` with: `Name`, `SetId`, `Wave`, `Pack`, `Opened`, `PackPoolSha256` (may be
    null), and `IReadOnlyList<WildFormat.Exclusion> Exclusions`. `WildFormat.Exclusion` has `CardId`, `Reason` and
    `Source`.
  - `internal static OfflinePoolPolicy.Member OfflinePoolPolicy.Member.FromCard(Card card, string setName)`, with Scope
    `"Wild"`. It copies:
    - Type, Cost, Attack, Health, Rarity and SpellSchool, using the catalog's spellings;
    - Classes: the `PrintedClassMask` classes, else `NEUTRAL`;
    - Races, with multi-race and `ALL` handled as `Card.IsRace`;
    - every nonzero tag.
- **Consumed by** W0-B to W0-F and W1.

- [ ] **Step 1: Write `data/formats/wild-v1.json`.** Its top-level keys:
  - `schemaVersion: 1`.
  - `alwaysWild`: `[{"name":"CORE","id":2},{"name":"EXPERT1","id":3},{"name":"HOF","id":4},{"name":"LEGACY","id":1635}]`.
  - `ignored`: `[{"name":"VANILLA","id":1646},{"name":"CORE_HIDDEN","id":1810}]`.
  - `neverWild`: `[{"id","reason"}]` for `EX1_180`, `EX1_188`, `EX1_189`, `EX1_577` and `EX1_614`, each with the reason
    copied from `LocalCardCatalog.QuarantineReasons`.
  - `sets`: one row per planned set, in release order, each
    `{"name","id","wave","pack","opened":false,"exclusions":[],"packPoolSha256":null}`.
  - Waves (G5): W1 = OG, GANGS, UNGORO, ICECROWN, LOOTAPALOOZA, GILNEAS, NAXX, BRM, KARA. W2 = EXPERT1, GVG, TGT,
    BOOMSDAY, TROLL, DALARAN, LOE, LEGACY. W3 onward are in the wave table of the procedure section.
  - Set ids: from the engine `CardSet` enum where it names the set, else from the `Card.Set` of the set's engine cards
    (recon `allsets/sets.json`).
  - `pack` false for the D2 sets and for LEGACY. EXPERT1's `pack` is the W2 question X6; put `null` there, and the
    parser accepts null only on a set that is not opened.

- [ ] **Step 2: Write the failing proof** `tests/engine-proof/WildFormatProof.cs` with `public static void Run()`. Its
  checks, each named in its message:
  - `ParsesAndValidates`:
    - schema 1;
    - unique names and ids;
    - every `id` matches the engine (enum value, or ≥1 collectible engine card with that `Set`);
    - `neverWild` ⊇ `LocalCardCatalog.QuarantinedIds`;
    - every opened pack set has a non-null `packPoolSha256` equal to `PackPoolSha256(PackCards(name))`.
  - `LegalityRule`:
    - `IsWildLegal` is true for one Standard card, `EX1_284` (HOF), one EXPERT1 non-wave card and one LEGACY non-wave
      card;
    - false for `OG_280` (OG not opened), `EX1_154` (EXPERT1 wave card, EXPERT1 not opened), a VANILLA card, a
      CORE_HIDDEN card and `EX1_614`;
    - with `OverrideOpenedForHarness(["OG"])` in a child run (see step 6), `OG_280` turns true.
  - `MemberRoundTrip`: for every `Standard` and `Past` member of `OfflinePoolManifest.Installed`,
    `Member.FromCard(Cards.FromId(id), m.Set)` equals the member on Type, Cost, Attack, Health, Rarity, SpellSchool,
    Classes (as a set) and Races (as a set), and every tag of the member has the same value in the derived one. Print
    the mismatch count per field, expected 0.
  - `StandardPoolUnchanged`: for each `PoolDestination`, the Standard `MatchRandomPool.All` ids and the
    `OfflineCardPools.Candidates` results equal the pre-change lists. The pre-change lists are hashed and printed by
    this proof run on the base commit; record the hash in the proof's source on the base run, in the same commit as the
    proof file. That is a new pin, not a re-record.
  - `WildPool`:
    - the Wild `MatchRandomPool.All` = Standard ∪ derived members (after the pool's own filters), with no id twice;
    - it contains no card of an unopened set and no `AddedCards` card;
    - in a Wild game an `OfflinePoolFilter` with `PoolScope.Standard` draws from Standard ∪ Wild members, and
      `PoolScope.Past` is unchanged.
  - `WildSnapshotMidDiscover`: a Wild game (`PoolFormat = GenerationFormat.Wild`, `FormatType.FT_WILD`, decks of
    EXPERT1 Discover cards, for example `EX1_573` on curve), played until a Discover is pending. Then
    `Game.LoadSnapshot(game.SaveSnapshot())`; the loaded game offers the same option ids, its pool `Format` is Wild,
    and both games played on by the same answers end with the same canonical hash.

- [ ] **Step 3: Run** `hrun python3 tests/run.py --suite engine-proof --artifacts $A`, then
  `hrun dotnet $A/build/bin/EngineProof/release/EngineProof.dll --wild-format-only`. Expect FAIL: `WildFormat` is not
  defined.

- [ ] **Step 4: Implement `WildFormat`** in `engine/SabberStoneCore/src/Model/WildFormat.cs`.
  - A closed-schema reader for this file's keys only, in the style of `Loader/CardFacts.cs`: strings without escapes
    other than `\"` and `\\`, integers, `true`/`false`/`null`, arrays and objects.
  - An unknown key, a duplicate key or a wrong type throws `InvalidDataException`.
  - Every list is built once (`Lazy`). Nothing touches `Cards` from the `Cards` static initializer.

- [ ] **Step 5: Wire the pool.**
  - `MatchRandomPool.WildExtra(manifest)` returns `WildFormat.WildMembers(manifest)`.
  - The per-manifest slot key becomes `(GenerationFormat, PoolDestination, string wildKey)`, where `wildKey` is `""`
    for Standard and `WildFormat.OpenedKey` for Wild.
  - `OfflineCardPools.Candidates(manifest, ...)` gains the game's `PoolFormat` (the `Game` overloads pass it; the
    manifest-only overloads keep Standard).
    - For Wild, `PoolScope.Standard` reads `manifest.Standard` ∪ `WildMembers` and `PoolScope.Wild` reads Standard ∪
      Past ∪ `WildMembers`, deduped by dbfId and ordered by dbfId.
    - The cache key gains `wildKey`.
  - Update the `GameConfig.PoolFormat` doc comment ("Wild is Standard plus the Wild-legal cards of `WildFormat`").

- [ ] **Step 6: Change the stated assertion in `MatchRandomPoolProof.WildHook`.**
  - It changes from "Wild equals Standard until a Wild list exists" to "Wild = Standard ∪ `WildMembers` and Standard is
    unchanged". This is the spec's change (G1), not a re-record.
  - Keep every other check of that method.
  - Register `WildFormatProof.Run()` after `MatchRandomPoolProof.Run()` (Program.cs:488), with slice
    `--wild-format-only`.
  - Add a child-process slice `--wild-format-opened OG` that calls `OverrideOpenedForHarness` first, used by
    `LegalityRule`.

- [ ] **Step 7: Run** the slice, then the whole `engine-proof`, `goldens`, `fuzz` and `cards` suites.
  - Expect all PASS and 0 changed golden games.
  - Other Wild-policy proofs (`ExoticMountsellerProof` wild row, `PastLegacyQualificationProof`, `ReprintIdentityProof`,
    `MatchRandomSamplerProof` lines 457-467) now see a larger Wild pool. If one of them pins a Wild count or hash and
    fails, do not change the pin: add it to the W0 moved-lines list (Open X1) and say which check.
  - Check that `MemberRoundTrip` printed 0 per field. If not, stop the pool wiring at step 5's state and report the
    fields and counts to the owner (Open X9): no allowlist.

- [ ] **Step 8: Check the snapshot fingerprint.**
  `hrun bash verify/bin/build-all.sh` (randplay only is enough: `verify/bin/builds.sh` with randplay), then run
  randplay. Expect the same `fingerprint=` and `regkeys` lines as `verify/baseline`.

- [ ] **Step 9: Commit**
  `git add data/formats/wild-v1.json engine/SabberStoneCore/SabberStoneCore.csproj engine/SabberStoneCore/src/Model/WildFormat.cs engine/SabberStoneCore/src/Model/MatchRandomPools.cs engine/SabberStoneCore/src/Model/OfflinePoolPolicy.cs engine/SabberStoneCore/src/Model/OfflineCardPools.cs engine/SabberStoneCore/src/Config/GameConfig.cs tests/engine-proof/WildFormatProof.cs tests/engine-proof/MatchRandomPoolProof.cs tests/engine-proof/Program.cs`,
  with message `feat(wild): Wild format data, legality and the Wild random pool` and the two trailers.

### Task W0.2: Wild legality and deck validation in the plugin (chunk W0-B)

**Files:**
- Modify:
  - `plugin/LocalCardCatalog.cs:79-120` (next to `IsStandard`/`NonStandardIds`);
  - `plugin/LocalShop.cs:597-610` (`ValidateDeck`);
  - `plugin/NativeUIProjection.cs:164-168` (`engineCardSets`).
- Test: `tests/shop/WildDeckRulesTests.cs` (new; registered in `tests/shop/Program.cs`).

**Interfaces:**
- **Produces:**
  - `internal static bool LocalCardCatalog.IsWildLegal(EngineCard card)`: `WildFormat.IsWildLegal` under
    `#if ENGINE_SOURCE`, else `IsStandard`.
  - `internal static IReadOnlyList<string> LocalCardCatalog.NonWildIds(IEnumerable<string> ids)`.
  - `internal const string LocalProfile.WildDeckFormat = "Wild"`, beside `StandardFormat = "Standard"`
    (LocalProfile.cs:485).
  - `LocalShop.ValidateDeck(..., bool standardOnly = true, string format = null)`: with `format == "Wild"`, each card
    must be `IsWildLegal` instead of `IsStandardCard`. The message is `"Invalid Wild deck: " + name`.
  - The copy limit stays `LocalCardCatalog.WithinCopyLimits` until Task W0.8 step 1 rules on C2.
- **Consumes:** `WildFormat` (W0.1).

- [ ] **Step 1: Write the failing tests.**
  - `WildDeckAcceptsClassic`: a 30-card Mage deck of owned `LocalCardCatalog.Current` EXPERT1 ids passes
    `ValidateDeck(..., standardOnly: false, format: "Wild")` and fails with `format: null, standardOnly: true`.
  - `WildDeckRefusesClosedSet`: the same deck with `OG_082` added throws `"Invalid Wild deck"`.
  - `WildDeckRefusesWaveCard`: with `EX1_154` added, it throws.
  - `NonWildIds`: in deck order, each id once.
  - `StandardDeckUnchanged`: every shipped recipe (`data/shop/recipes-v1.json`) still validates exactly as before.
- [ ] **Step 2: Run** `hrun python3 tests/run.py --suite shop --artifacts $A`. Expect FAIL (no `IsWildLegal`).
- [ ] **Step 3: Implement** the three members above.
  - `engineCardSets` (NativeUIProjection.cs:164-168) also keeps a set whose cards are lifted (`WildFormat.Lifts`), so
    an opened set's projection is answered.
  - At W0 nothing is lifted, so it returns the same set.
- [ ] **Step 4: Run** `shop`. Expect PASS.
- [ ] **Step 5: Commit** the three plugin files and the test, with message `feat(wild): Wild deck legality in the plugin`.

### Task W0.3: ownership, crafting and the ledger universe (chunk W0-B)

**Files:**
- Modify:
  - `plugin/LocalShop.cs:587-595` (beside `StandardCollectionCards`) and `1046-1056` (`ledgerCards`);
  - `plugin/LocalCrafting.cs:42-44`;
  - `plugin/LocalProfileCheats.cs:14-18`.
- Test: `tests/progression/WildOwnershipChecks.cs` (new; registered in the no-argument run of
  `tests/progression/Program.cs`).

**Interfaces:**
- **Produces:**
  - `internal static IEnumerable<EngineCard> LocalShop.WildCollectionCards`: `WildFormat.SetCards(set.SetId)` for every
    opened set, empty at W0.
  - `ledgerCards` = today's list + `WildCollectionCards`.
  - `LocalCrafting.CraftableIds` = `StandardCollectionCards` ∪ `WildCollectionCards`. `GetIneligibility` is unchanged,
    so hero cards stay `HeroOrNonCard` (Open W1-3).
  - `UnlockEverything` (LocalProfileCheats) also grants `WildCollectionCards`.
- **Consumes:** W0.1, W0.2.

- [ ] **Step 1: Write the failing checks.**
  - `StandardLedgerUnchanged`: the ids of `StandardCollectionCards`, of `ledgerCards` and of
    `LocalCrafting.CraftableCardIds` equal their pre-change lists. Pin each as a sha256 printed on the base commit: a
    new pin, recorded in this commit.
  - `OpenedSetOwnable`: run in a child process with `WildFormat.OverrideOpenedForHarness(["OG","NAXX"])`, through a new
    `--wild-opened` argument of the progression program. Then:
    - `OG_134` (Yogg-Saron) and `FP1_001` are `KnownLedgerCard`, craftable at 1600 and 40;
    - a profile can craft and disenchant them;
    - `CraftableCardIds` grew by exactly the two sets' non-FREE, non-hero collectible cards.
  - `ClosedSetNotOwnable`: without the override, `OG_134` is not craftable (`NotInCraftableSets`) and not in the ledger.
- [ ] **Step 2: Run** `hrun python3 tests/run.py --suite progression --artifacts $A`. Expect FAIL.
- [ ] **Step 3: Implement.**
  - `WildCollectionCards` is a `Lazy` built after the override, the same way `ledgerCards` is.
  - Collection achievements (`LocalProfileAchievements.cs:255`, `AchievementPersistenceChecks`) keep reading
    `StandardCollectionCards`: unchanged.
- [ ] **Step 4: Run** `progression`, `shop`, `cards` and `ladder-extended`. Expect PASS.
- [ ] **Step 5: Commit** with message `feat(wild): opened sets are ownable and craftable`.

### Task W0.4: Wild pack types, pools and the pack ledger (chunk W0-C)

**Files:**
- Modify:
  - `plugin/FairPackRules.cs:44-58, 148-175, 228-274`;
  - `plugin/LocalProfile.cs:1070-1075` (`NextPackType`), `1150-1192` (`CommitPack`) and `2483` (unchanged: reward
    packs stay Standard), plus `AddPacks`;
  - `plugin/LocalShop.cs:1100-1125` (`packCardIds`, `ValidateV10`) and the product index (`Product`, `Products`);
  - `plugin/NativeUIProjection.cs:985-1010`.
- Tests: `tests/fair-packs/Program.cs` (new groups) and `tests/shop/WildPackLedgerTests.cs` (new).

**Interfaces:**
- **Produces** in `FairPackRules`:
  - `IReadOnlyList<string> WildPackTypes`: opened sets with `pack: true`, in release order.
  - `IReadOnlyList<string> PlannedWildPackTypes`: every set with `pack: true`.
  - `IReadOnlyList<string> AllPackTypes` = `[Legacy] + PackTypes + WildPackTypes`.
  - `IsKnown(type)` is true also for `PlannedWildPackTypes`, so saves keep loading.
  - `bool IsOpenable(string type)`: Legacy, a Standard type, or a `WildPackType` with a resolved booster.
  - `bool TryNativeBoosterId(string type, out int id)`. `NativeBoosterId` throws for a Wild type with no resolved
    booster.
  - `static void RegisterRuntimeBoosters(IReadOnlyDictionary<string,int> map)`: once per process; keys must be
    `PlannedWildPackTypes`.
  - `GetPool(type)` for a Wild type builds `new Pool(WildFormat.PackCards(type))`. For an opened set it first checks
    `PackPoolSha256` against the pin, else it throws `"Wild pack pool hash mismatch: " + type`.
  - `LocalShop.WildPackProducts`: one `LocalShopProduct` per `WildPackTypes` entry, with:
    - `Id = "pack-wild-" + type.ToLowerInvariant().Replace('_','-')`;
    - `Kind "Pack"`, `Price LocalEconomy.PackPrice`, `MinQuantity 1`, `MaxQuantity 50`, `PackType = type`;
    - `Description` = the text of `pack-standard`.
  - `LocalShop.Product(id)` and the products list include them. `Validate()` and `catalog-v1.json` are unchanged.
  - Pack ledger: wild types use the existing `UnopenedPacks` and `PackCounters` lists.
    - A counters row for a wild type is added by `AddPacks` on first use.
    - `ValidateV10` accepts exactly `[Legacy] + PackTypes`, plus at most one row per `PlannedWildPackTypes` entry.
    - A save without wild rows serializes byte-identically.
  - The `NativeUIProjection` stacks and `PackTypeForBooster` iterate `AllPackTypes` and skip a type for which
    `TryNativeBoosterId` is false. That type is logged once per session with `WILD_PACK <type> not shown: <reason>`.
- **Consumes:** W0.1 and W0.3.

- [ ] **Step 1: Write the failing tests.**
  - fair-packs `WildPools`:
    - for every planned pack set, `new Pool(WildFormat.PackCards(set))` builds;
    - it holds no card outside the set, no FREE card, no exclusion, no `neverWild` card and no unlifted wave card;
    - the rarity minimums hold;
    - print each set's `PackPoolSha256`.
  - fair-packs `WildStatistics`: for each W1 pack set (as `--wild-opened` child run), run 10,000 seeded packs through
    `Generate`.
    - The first slot is Rare or better in every pack.
    - Legendary pity holds at 40, and within the first 10.
    - Epic pity holds at 10.
    - No card exceeds its playset while unacquired cards remain.
    - Observed rarity rates fall within the existing `Statistics` tolerances.
  - fair-packs `StandardUnchanged`: `PackTypes`, `MetaHash` and both golden files pass unchanged; this is the existing
    `Golden()`, which must still pass.
  - shop `WildPacksSurviveClosedSet` (Review Focus 1):
    - a profile buys and holds 3 OG packs under an `OG` override;
    - it reloads in a process without the override: it loads, `PackInventory` still shows 3 OG, `IsOpenable("OG")` is
      false, and `OpenPack("OG")` throws `InvalidOperationException` with a clear message;
    - with the override and a registered booster, it opens all three;
    - `ValidateV10` accepts the save in both processes.
  - shop `WildProductsOnlyWhenOpened`: products are unchanged at W0; with the override, `pack-wild-og` exists at
    price 100.
- [ ] **Step 2: Run** `fair-packs` and `shop`. Expect FAIL.
- [ ] **Step 3: Implement** the members above. `RewardPackSet`, Arena, tier rewards and the welcome gift keep reading
  `PackTypes`: Wild packs are never a reward in W0-W1.
- [ ] **Step 4: Run** `fair-packs`, `shop`, `progression`, `ladder-extended` and `projection`. Expect PASS, and both
  pack golden files unchanged.
- [ ] **Step 5: Commit** with message `feat(wild): Wild pack types, pinned pools and the pack ledger`.

### Task W0.5: runtime booster resolution and a shop that skips a pack it cannot show (chunk W0-D)

**Files:**
- Create: `plugin/BoosterResolution.cs`, client-free.
- Modify:
  - `plugin/NativeShop.cs:75-103` (catalogue seeding, the `excluded` path) and `1661-1669` (`EvaluatePrerequisite`);
  - `plugin/OfflineProbe.csproj` only if the file is not picked up by the existing glob;
  - `tests/shop/ShopTests.csproj` (compile `BoosterResolution.cs`).
- Test: `tests/shop/WildBoosterTests.cs` (new; registered in `tests/shop/Program.cs`).

**Interfaces:**
- **Produces:**
  - `internal sealed class BoosterRow { int Id; int? CardSetId; string StorePrefab; }`.
  - `internal static IReadOnlyList<(string Set, int? Booster, string Status)> BoosterResolution.Resolve(IEnumerable<BoosterRow> rows, IReadOnlyList<(string Name,int SetId)> planned, ISet<int> reserved)`.
    - Status is one of `found`, `no booster`, `no store art`, `no set link`, `duplicate booster`, `shared booster`.
    - `reserved` = 1 (LEGACY) plus every Standard type's `NativeBoosterId`.
  - In `NativeShop`: `ResolveWildBoosters()` runs once after `GameDbf.IsLoaded`, before the catalogue is seeded.
    - It reads every `GameDbf.Booster` record. `CardSetId` is read by reflection through `AccessTools.Property` on
      `BoosterDbfRecord`: the first int property whose name contains `CardSet`. None found gives `no set link` for
      every planned pack, plus one log line naming the record's properties.
    - It logs one line per planned pack set, opened or not:
      `WILD_PACK <SET> booster=<id|-> <status>`.
    - It calls `FairPackRules.RegisterRuntimeBoosters` with the `found` ones.
  - Catalogue seeding sends a pack product whose booster record or `StorePrefab` is missing to the existing `excluded`
    path, with its reason. `EvaluatePrerequisite` then checks only offered products, so one bad booster no longer fails
    the shop.
- **Consumes:** W0.4 (`RegisterRuntimeBoosters`, `TryNativeBoosterId`, `PlannedWildPackTypes`).

- [ ] **Step 1: Write the failing tests** (`ResolveEdgeRows`, Review Focus 3). Each is a table of fake rows:
  - one matching row with art gives `found`;
  - a row without art gives `no store art`;
  - no row gives `no booster`;
  - rows with no set id give `no set link`;
  - a row whose id is in `reserved` gives `duplicate booster`;
  - two planned sets on one row both give `shared booster`;
  - the output is in planned order, one entry per planned set.
  - `ShopSkipsBrokenPack` (with the existing shop test harness): a Standard pack product whose fake booster has no
    `StorePrefab` is excluded with reason `booster <id> store asset reference missing`, and every other product is still
    offered.
- [ ] **Step 2: Run** `shop`. Expect FAIL.
- [ ] **Step 3: Implement.** The native part stays in `NativeShop.cs`; the pure resolution in `BoosterResolution.cs`.
- [ ] **Step 4: Run** `shop`, `native-bindings-logic` and `recipe-picker`. Expect PASS.
- [ ] **Step 5: Commit** with message `feat(wild): resolve Wild boosters from the client at runtime`.

### Task W0.6: the Wild format, deck format and the Wild queue (chunk W0-E)

**Files:**
- Modify:
  - `plugin/NativeFormatLock.cs:1-110`: Wild selectable; Classic and Twist stay greyed "Coming later";
  - `plugin/NativeFormatWild.cs:33-38`: `IsCardValidForFormat(FT_WILD)` answers `LocalCardCatalog.IsWildLegal`;
  - `plugin/NativeDeckEditorSave.cs:9-12, 135-150, 366-367`;
  - `plugin/NativeDeckEditor.cs:79`;
  - `plugin/ClientBridge.cs:672`;
  - `plugin/NativeUIProbe.cs:602, 1140`;
  - `plugin/LocalProfile.cs`: `LocalCustomDeck.Format` (208), `WildCards`/`NotPlayableReason`/`IsDeckComplete`
    (1422-1455), the deck save path, and `LocalMatchRecord`;
  - `plugin/LocalDecks.cs:15` (`LocalDeck.Format`);
  - `plugin/LocalLadder.cs:369, 458, 551`;
  - `plugin/NativeMatch.cs:878-889`.
- Tests: `tests/ladder/WildQueueChecks.cs` (new), `tests/progression/DeckFormatChecks.cs` (new), and
  `tests/native-bindings-logic` (the format-lock source pins).

**Interfaces:**
- **Produces:**
  - `LocalCustomDeck.Format` takes `"Standard"` or `"Wild"`; null still means Standard.
  - `LocalDeck.Format` (string, null = Standard) is set by `ResolveCustomDeck`.
  - `NativeUIProjection.WildPlayMode` (bool) is the picker's Ranked format. It is remembered per save in
    `LocalProfileData.PlayFormat` (null or `"Wild"`, with `ShouldSerializePlayFormat` false when null), the same way
    `PlayMode` remembers Casual.
  - `NativeUIProbe.LocalDeckFormat` becomes a property: `FT_WILD` when `WildPlayMode`, else `FT_STANDARD`.
  - `internal static FormatType NativeUIProbe.DeckFormatType(string format)` gives each deck header's `FormatType`
    (`ExpectedHeader`).
  - `SupportedNativeEnvelope` accepts `FT_STANDARD` and `FT_WILD`.
  - Saving a deck from the client writes `Format` from `CollectionDeck.FormatType`.
  - The queue rule, `LocalProfile.CanQueue(long deckId, string queueFormat, bool casual)`:
    - Standard ranked: a Standard deck with no Wild card;
    - Wild ranked: any deck whose cards are all Wild-legal;
    - Casual plays the deck's own format. Which decks the Casual picker lists is the client's own `VFT_CASUAL` list.
  - `NotPlayableReason` names the format rule that failed.
  - `LocalMatchRecord.Format`: null = Standard, `"Wild"` for a match on the Wild pool (`ShouldSerialize` false when
    null).
  - `NativeMatch`: `PoolFormat = deck.Format == "Wild" || queue is Wild ? GenerationFormat.Wild : Standard`.
    `FormatType` stays `FT_WILD` as today.
  - Wild queue opponents are today's NPC world and decks (`data/npc/*`, unchanged; spec flag). The queue's rating input
    is the Wild ladder of Task W0.7.
- **Consumes:** W0.2.

- [ ] **Step 1: Write the failing tests.**
  - `QueueFormatRules` (Review Focus 2):
    - a Standard deck queues Standard ranked, Wild ranked and Casual;
    - a Wild deck with `EX1_284` queues Wild ranked and Casual (Wild pool) but not Standard ranked, with the
      Wild-card reason;
    - a deck holding a card that is not Wild-legal queues nowhere.
  - `DeckFormatFollowsClient` (Review Focus 5):
    - saving a deck header with `FT_WILD` stores `"Wild"`; with `FT_STANDARD` it stores `"Standard"`;
    - a Wild deck holding `EX1_284`, converted to Standard, saves, is refused by Standard ranked, and its reason lists
      `EX1_284`.
  - `SaveBytesUnchanged`: a V17 fixture profile with no Wild data round-trips byte-identically.
  - `PoolFormatFromDeck`: the native match config built for a Wild deck has `PoolFormat` Wild; for a Standard deck in
    the Standard queue it is Standard.
- [ ] **Step 2: Run** `ladder`, `progression` and `native-bindings-logic`. Expect FAIL.
- [ ] **Step 3: Implement.**
  - The format-lock source pins in `tests/native-bindings-logic` assert the lock's text. Update the pins that name
    "Wild" as locked to the new rule (Wild selectable, Classic and Twist locked); this is the spec's change.
  - Every other pin stays.
- [ ] **Step 4: Run** `ladder`, `ladder-extended`, `progression`, `progression-extended`, `native-bindings-logic`,
  `projection` and `native-match-logic`. Expect PASS.
- [ ] **Step 5: Commit** with message `feat(wild): Wild format, deck format and queue`.

### Task W0.7: the Wild rank (chunk W0-E)

**Files:**
- Modify:
  - `plugin/LocalProfile.cs:310-315` (`LocalProfileData`): `WildLadderState`, `WildCasualRating`;
  - `plugin/LocalProfileLadder.cs:10-60`;
  - `plugin/NativeGameplayRank.cs:72-74`;
  - `plugin/NativeResultsUI.cs:324-336`;
  - `plugin/NativeTierRewards.cs:83`;
  - `plugin/NativeUIProbe.cs:1140`.
- Test: `tests/ladder/WildLadderChecks.cs` (new).

**Interfaces:**
- **Produces:**
  - `LocalProfile.LadderFor(string format)` returns `LadderPosition`. `Ladder` stays `LadderFor(null)`.
  - `RankedMatches(profile, format)` filters on `LocalMatchRecord.Format`.
  - The Wild ladder starts fresh (`LadderRules` start) and is stored in `WildLadderState` (null until the first Wild
    ranked settlement; `ShouldSerialize` false when null).
  - `WildCasualRating` is separate, seeded like the Standard one.
  - The native medal for `FT_WILD` is projected from `LadderFor("Wild")`.
  - Tier rewards in Wild: the receipts record stars. No tier reward is granted for a Wild tier until Open W0-2 is
    answered: a held reward, never a guessed one.
- **Consumes:** W0.6 (`LocalMatchRecord.Format`).

- [ ] **Step 1: Write the failing tests.**
  - `WildLadderSeparate`: three Wild ranked wins move only the Wild stars; the Standard ladder, the Standard casual
    rating and every Standard receipt stay equal.
  - `WildCasualSeparate`: the same holds for Casual.
  - `QuestsCountWild`: a Wild win advances "win N games" quests and match gold exactly as a Standard win (C7).
  - `WildTierRewardHeld`: crossing a Wild tier grants nothing and logs `WILD_RANK tier reward held: owner question W0-2`.
- [ ] **Step 2: Run** `ladder`. Expect FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** `ladder`, `ladder-rules`, `ladder-extended`, `tier-presentation`, `progression` and `projection`.
  Expect PASS.
- [ ] **Step 5: Commit** with message `feat(wild): a separate Wild rank`.

### Task W0.8: the deck-rule research (C2), the exposure harness and the per-set pack checks (chunk W0-F)

**Files:**
- Create:
  - `verify/suites/wild/c-wild-exposure/{Program.cs,PlayGame.cs,WildExposure.csproj}`. `PlayGame.cs` is a copy of
    `verify/suites/p9/c-bosspilot-run/PlayGame.cs`, and the csproj is modelled on `BossPilotRun.csproj` (AssemblyName
    `AiHarness`, plus `plugin/LocalShop.cs`'s dependencies only if the deck path needs them; prefer
    `LocalCardCatalog.IsWildLegal` + `LocalCardCatalog.WithinCopyLimits` + `DeckbuildingRules.Validate`, the same calls
    `LocalShop.ValidateDeck` makes for Wild).
  - `docs/superpowers/specs/2026-12-07-wild-sources.md`, the source list for C2 (each wave's exclusions and exposure summaries go in `2026-12-07-wild-sources-w<N>.md`).
- Modify:
  - `verify/lib/suites.sh:4-26`: BUILD_LIST entry 104 `wild/c-wild-exposure`, built only;
  - `verify/bin/bp.sh` (mode list and the case);
  - `verify/README.md` §4;
  - `plugin/LocalCardCatalog.cs:204-206` (`CopyGroup`/`WithinCopyLimits`) only if step 1 finds a sourced rule that
    differs.

**Interfaces:**
- **Produces:** `bp.sh wildset <SET> <k>` (one run per call; then `bp.sh same wildset-<SET>`) and
  `bp.sh wildcard <SET> <id,id> <k>`.
  - The environment provides `SEED_BASE` (default 9300000) and `GAMES` (default 4 per card).
  - Output: one `C card=<id> decks=<n> drawn=<n> played=<n>` line per card of the set, and one summary line
    `S set=<SET> cards=<n> unplayed=<n> games=<n> faults=<n> fallbacks=<n> swallowed=<n> snapshots=<n> snapfail=<n> poolsha=<hex>`.
  - The pass rule (G4): `unplayed=0 faults=0 fallbacks=0 swallowed=0 snapfail=0`, run 1 = run 2, and the fair-pack
    groups of Task W0.4 pass for the set.
- **Consumes:** W0.1-W0.4.

- [ ] **Step 1: C2, the deck copy limit across same-name copies.**
  - Research retail's Wild rule for a CORE id, a LEGACY id and an EXPERT1 id of one card in one deck. Sources:
    hearthstone.wiki.gg "Deck" and "Core set"; the client's tag 1413 (DECK_RULE_COUNT_AS_COPY_OF_CARD_ID), which
    `LocalCardCatalog.CopyGroup` already reads for Core ids; and the engine's `Card.Identity` (#225).
  - Write the finding with its source in the sources file.
  - If it is sourced and `WithinCopyLimits` already enforces it for every id pair a Wild deck can hold, write that and
    change no code.
  - If it is sourced and not enforced, extend `CopyGroup` from `Card.Identity` and add the test
    `tests/shop/WildDeckRulesTests.cs: CopyLimitAcrossPrintings`.
  - If it is unsourced, add it to Open (W0-1) and stop this step. No set opens before it is answered (C2).
- [ ] **Step 2: Write the harness.**
  - It calls `WildFormat.OverrideOpenedForHarness([SET])` first.
  - Decks for each class: the set's cards of that class plus its neutral cards, spread so each card is in ≥ `GAMES`
    decks, then filled to the deck size with Wild-legal Classic or Standard cards by a fixed ordinal rule. Each deck
    passes the same checks `LocalShop.ValidateDeck(..., format: "Wild")` makes. A multi-class card goes in each of its
    classes' decks in turn.
  - Each game: `FormatType.FT_WILD`, `PoolFormat = GenerationFormat.Wild`, the fair AI on both sides (`PlayGame.Loop`,
    unchanged), and seed `SEED_BASE + g`.
  - At every pending Discover or Choose: `SaveSnapshot`, then `LoadSnapshot`. Compare the option ids and continue on the
    loaded game; a difference counts `snapfail`.
  - "played" = the card left the hand by a play action of either side.
  - `wildcard` mode puts the named ids in the opening hand (kept in the mulligan) for `GAMES` games each.
- [ ] **Step 3: Self-check on an always-Wild set.**
  - Run `hrun bash verify/bin/builds.sh only wild/c-wild-exposure`, then `hrun bash verify/bin/bp.sh wildset HOF 1` and
    `... 2`, then `bp.sh same wildset-HOF`.
  - Expect the pass rule. A FAULT or fallback here is a harness or engine bug: fix it in this chunk if it is in the
    harness; if it is in the engine, report it (Open X3).
- [ ] **Step 4: Commit** the harness, the registry, bp.sh, the README and the sources file, with message
  `test(wild): per-set exposure harness and the C2 research`.

### Task W0.9: W0 close-out

- [ ] **Step 1: Merge** `feature/wild-w0d`, `-w0e`, `-w0f`, `-w1f` and `-w1g` into `feature/wild` (`git merge --no-ff`,
  no rebase).
- [ ] **Step 2: Run once.**
  - `hrun python3 tests/run.py --artifacts $A` (all `ci` suites).
  - `hrun bash verify/bin/build-all.sh`.
  - `hrun bash verify/bin/gen.sh`: all six generated files must come out unchanged.
  - `hrun bash verify/bin/final.sh runs1 runs2 same`.
  - randplay and selfplay.
  - The bosspilot modes the fixes of W1-F touch: `bp.sh` for the modes holding UNG_061/LOOT_051 decks. Get them from
    `grep -l 'UNG_061\|LOOT_051' verify/baseline/bp/*`.
  - Ask the owner before the hours-long full `final.sh` set.
  - Expect:
    - every `ci` suite PASS;
    - 0 changed golden games;
    - `fingerprint=` unchanged;
    - Standard digests unchanged: selfplay `B79E3FAF857F2844`, the randplay line set of `verify/baseline`.
    - Any line that moves goes on the W0 moved-lines list with its cause. Nothing is re-recorded (Open X1, X2).
- [ ] **Step 3: One review.** Use superpowers:requesting-code-review on the most capable model, over the W0 diff,
  against the spec, the Global Constraints and the Review Focus.
- [ ] **Step 4: One fix batch.** Rerun only the checks the fixes touch. Commit as `fix(wild): W0 review findings`.
- [ ] **Step 5: Handoff and test package.**
  - Write HANDOFF.md §3.13 "Wild format (W0)". It covers:
    - what W0 changes;
    - the moved lines;
    - the Open items;
    - the client-tier suites not run here (`native-bindings`, `native-match` with R7, `engine-proof-client`,
      `transport-invariants`);
    - the roll-back note: a save that holds Wild packs, a Wild ladder or a `"Wild"` deck does not load in an older
      build.
  - Build the plugin on the PC path of HANDOFF §7 (the cloud cannot). The two DLLs go to `$S/wild/live/w0/`, with
    `$S/wild/live/w0/how-to-test.md` from "Owner's live test: W0".
  - Commit HANDOFF.md as `docs(handoff): Wild format W0 close-out`.

### Owner's live test: W0

Run `SoloStone.exe dev-update <folder>` with `SoloStone.Plugin.dll` and `SabberStoneCore.dll` from the Installer build.
Send back every `WILD_PACK`, `WILD_RANK` and `NATIVE_FORMAT` line. With the client, also run
`python tests/run.py --client <Hearthstone folder>`: `native-bindings`, `native-match` (R7) and `engine-proof-client`.

1. **Standard is unchanged.**
   - The picker offers Standard Ranked and Casual as before.
   - The shop shows the same six pack tiles and every other tile.
   - Opening a Standard pack and a mass opening work as before.
   - The Standard rank is unchanged.
2. **Booster lines (answers O2).**
   - One `WILD_PACK <SET> booster=<id> <status>` line per planned pack set (OG, GANGS, UNGORO, ICECROWN, LOOTAPALOOZA,
     GILNEAS, then the W2+ sets).
   - If the log says `no set link`, send the property list line too.
   - No Wild tile is shown yet (nothing is opened).
3. **The format picker.** Wild is selectable; Classic and Twist stay greyed with "Coming later".
4. **A Wild deck.**
   - In Collection, make a new Wild deck holding a Classic or Hall of Fame card you own (for example Azure Drake).
   - The Wild notice and filters behave as retail. A card of a closed set (any Whispers of the Old Gods card) is not
     offered.
   - Save, restart, and the deck is still Wild.
5. **Wild Ranked.**
   - Play a Wild ranked match with that deck. The Wild medal starts fresh, and the result screen moves only the Wild
     rank.
   - The Standard medal is unchanged afterwards.
   - Crossing a Wild tier logs `WILD_RANK tier reward held`.
6. **Format rules.**
   - A Standard deck plays in Wild Ranked.
   - The Wild deck is refused in Standard Ranked with the Wild-card message.
   - Casual plays the selected deck.
7. **A real drag.** In the Wild match, drag-play a Discover card from the hand with the mouse (not test control `act`).
   The Discover shows, and the chosen card appears in hand.
8. **Restart mid-match.** Restart while a Discover is open in a Wild match. The match comes back with the same options.

---

## W1: OG, GANGS, UNGORO, ICECROWN, LOOTAPALOOZA, GILNEAS; craft only NAXX, BRM, KARA

### Task W1.1: the UNG_061 and LOOT_051 fixes (chunk W1-F; runs from day one)

**Files:**
- Modify:
  - `engine/SabberStoneCore/src/Actions/CardClassRules.cs`: the new shared helper;
  - `engine/SabberStoneCore/src/Actions/Wave10Rules.cs:354-356` and
    `engine/SabberStoneCore/src/CardSets/Standard/Wave4M16CardsGen.cs:44`: these move onto the helper;
  - `engine/SabberStoneCore/src/CardSets/Standard/Wave4M15BCardsGen.cs:149`: if the predicate is the same triple;
  - `engine/SabberStoneCore/src/CardSets/UngoroCardsGen.cs:1558-1573`;
  - `engine/SabberStoneCore/src/CardSets/LootapaloozaCardsGen.cs:152-161, 232-234`.
- Test: `tests/cards/Program.cs` (new scenarios).

**Interfaces:**
- **Produces:** `public static bool CardClassRules.FromAnotherClass(Card card, CardClass heroClass)`, which is
  `card.Class != NEUTRAL && card.Class != INVALID && card.Class != heroClass`. This is the predicate `Wave10Rules.FromOtherClass` already uses ("Neutral cards are of no class").
  - AGENTS.md's helper rule applies: the copies with exactly this predicate move onto the helper, so their behaviour is
    unchanged.
  - The copies that differ (for example `GilneasCardsGen.cs:1302` GIL_672 and `SelfCondition.HoldingAnotherClassCard`
    DAL_714, which count Neutral) are **not** changed. They are Open W1-5.

- [ ] **Step 1: Write the failing card scenarios** in `tests/cards/Program.cs`.
  - `ObsidianShardIgnoresNeutral`: a Rogue plays two Neutral cards and one Mage card (`CS2_029`); UNG_061 in hand costs
    4 - 1 = 3 (UNG_061 costs 4, facts tag 48).
  - `ObsidianShardCountsPlayedFromAnotherClass`: two copies of a Mage card cast give cost 2.
  - Multi-class cards (GANGS Kabal etc.) are left out of this test: Open W1-4.
  - `JasperSpellstoneSpellDamage`: with a `CS2_142` Kobold Geomancer (+1 Spell Damage), LOOT_051 deals 3 and the upgrade
    LOOT_051t1 deals 5. The source is the card text's `$` marker (`Deal $2 damage`, `@spelldmg`), retail's
    spell-damage notation.
- [ ] **Step 2: Run** `hrun python3 tests/run.py --suite cards --artifacts $A`. Expect FAIL on all three.
- [ ] **Step 3: Implement.**
  - The helper, as above.
  - UNG_061's `AdaptiveCostEffect` counts the `PlayHistory` entries where `FromAnotherClass(entry.SourceCard, heroClass)`.
  - LOOT_051 and LOOT_051t1 take `new DamageTask(n, EntityType.TARGET, true)`, matching LOOT_051t2 at :256.
- [ ] **Step 4: Run** `cards`, `goldens`, `engine-proof`, `fuzz` and `ai-golden`.
  - Expect PASS, and 0 changed golden games. Neither card is in a golden deck: if one is, stop and report (Open X2).
  - The verify lines these fixes move (Dungeon Run, Monster Hunt, Rumble Run, Heist and Tombs decks hold UNG_061 and
    LOOT_051; `docs/design/restoration-ledger.csv:2791, 4369`) are listed in W0.9 step 2. They are not re-recorded.
- [ ] **Step 5: Commit** with message `fix(cards): UNG_061 ignores Neutral cards; LOOT_051 takes Spell Damage`.

### Task W1.2: W1 exclusions, sources and craft-only rows (chunk W1-G)

**Files:**
- Modify: `data/formats/wild-v1.json` (the W1 rows' `exclusions` only). Create:
  `docs/superpowers/specs/2026-12-07-wild-sources-w1.md`.

- [ ] **Step 1: Research each W1 pack set.**
  - For each of OG, GANGS, UNGORO, ICECROWN, LOOTAPALOOZA and GILNEAS, find every collectible card that was **never in
    that set's retail packs**: launch grants, prologue or quest rewards, pre-purchase or event cards.
  - Use the set's wiki page "Card list", its "Acquisition" notes and the card's own page.
  - Candidates to check, not to assume:
    - OG_280 C'Thun and OG_281 Beckoner of Evil (the OG launch grant);
    - ICC_314 The Lich King (the ICC prologue);
    - every Legendary whose wiki page names an acquisition other than packs.
  - Each exclusion is a row `{"id","reason","source":"<wiki URL> (retrieved 2026-12-xx)"}` in that set's `exclusions`.
  - A candidate with no source is an Open item (W1-1) and stays in the pool until answered. It does not block the other
    sets.
- [ ] **Step 2: Hall of Fame cards.** List in the sources file the six GILNEAS cards whose engine set is HOF:
  GIL_130, GIL_530, GIL_692, GIL_826, GIL_837 and GIL_838. `PackCards("GILNEAS")` does not hold them, because their
  `Card.Set` is 4. Whether retail's Witchwood packs still contain them is Open W1-2; no code change until answered.
- [ ] **Step 3: Check the pools.** `hrun dotnet $A/build/bin/FairPackTests/release/FairPackTests.dll` (the `WildPools`
  group) shows every W1 pool still passes the rarity minimums after the exclusions.
- [ ] **Step 4: Commit** `wild-v1.json` and the sources file, with message `data(wild): W1 pack exclusions with sources`.

### Task W1.3: W1 exposure runs (chunk W1-H)

- [ ] **Step 1: Run each set.** For each SET in OG, GANGS, UNGORO, ICECROWN, LOOTAPALOOZA, GILNEAS, NAXX, BRM and KARA,
  one at a time:
  - `hrun bash verify/bin/bp.sh wildset <SET> 1`, `... 2`, then `bash verify/bin/bp.sh same wildset-<SET>`;
  - for any `unplayed` card, `bp.sh wildcard <SET> <ids> 1|2` until `unplayed=0`;
  - logs to `$S/wild/w1/`.
- [ ] **Step 2: Triage.** A FAULT, fallback, swallowed exception or `snapfail` is a bug in the set's wave (spec
  non-goals).
  - If the retail behaviour is sourced, fix it in the engine card file and add a card scenario in `tests/cards`.
  - If not, add it to Open and keep the set closed.
  - Rerun only that set.
- [ ] **Step 3: Pack checks.** For the pack sets, `fair-packs` `WildPools` and `WildStatistics` pass. Record each
  `PackPoolSha256`.

### Task W1.4: open the W1 sets (chunk W1-H)

- [ ] **Step 1: Open each passing set.** In `wild-v1.json`, a set whose run passed gets `opened: true` and (pack sets)
  `packPoolSha256` = the recorded hash, in the same commit as its exposure summary. The summary is
  `docs/superpowers/specs/2026-12-07-wild-sources-w1.md` § "Exposure", with its `S` line and run date per set.
  - A set with an open item stays closed. The other sets do not wait (C3).
- [ ] **Step 2: Run** `engine-proof` (`WildFormatProof` checks the pins), `fair-packs`, `shop`, `progression` and
  `cards`.
  - Expect PASS.
  - Proof lines that print Wild pool sizes change: that is expected and is not a pin.
  - Any pinned count or hash that moves goes on the W1 moved-lines list (Open X1).
- [ ] **Step 3: Commit** with message `feat(wild): open the W1 sets` (one commit per set is fine).

### Task W1.5: W1 close-out

- [ ] **Step 1: Run once.** The full `ci` run, `verify/bin/final.sh runs1 runs2 same`, randplay and selfplay. Expect
  Standard and adventure digests unchanged except the X2 lines.
- [ ] **Step 2: Review and fix.** One review of the W1 diff, then one fix batch, then HANDOFF.md §3.13 "W1".
- [ ] **Step 3: Test package.** Copy the two DLLs to `$S/wild/live/w1/` with `how-to-test.md`.

### Owner's live test: W1

Use the same dev-update. Send back the `WILD_PACK` lines. On a client PC, also run `native-match` (R7) with
`--client`: no W1 card has been through the R7 sweep yet.

1. **Shop.** A tile per W1 pack set whose line says `found`, at 100 gold. A set whose line says `no booster` or `no store
   art` has no tile, and its cards are still craftable (O2 answer).
2. **Packs.**
   - Buy 2 OG packs and open one alone: the reveal shows 5 cards, at least one Rare or better.
   - Mass-open the rest.
   - Restart: the counts are right.
3. **Collection.**
   - The W1 sets show under their set filters, as Wild.
   - Craft and disenchant one NAXX, one BRM and one KARA card.
   - A Death Knight hero card from ICECROWN is craftable at the Legendary cost (owner answer W1-3).
4. **Wild play with W1 cards.**
   - Build a Wild deck with W1 cards and play Wild Ranked.
   - Drag-play these with the mouse (client drop prediction, TESTING.md):
     - an ICECROWN Death Knight hero card: the new hero power replaces the old one;
     - an Un'Goro Adapt minion: the choice shows;
     - a GANGS Kabal card that Discovers;
     - a weapon replacing a weapon.
   - Each card ends where the engine put it.
5. **Fixes.**
   - Obsidian Shard's cost ignores Neutral cards you played.
   - Lesser Jasper Spellstone deals 3 with one Spell Damage.
6. **Standard and adventures.**
   - A Standard deck refuses W1 cards (the Wild notice).
   - Dungeon Run, Monster Hunt, Rumble Run, the Heist and Tombs open and play as before.

---

## W2 onward: the repeatable "open a wave" procedure

The waves run in order: W2, W3, then W4 and later, as listed below. Each wave is three chunks:
1. P-fix: the bug fixes, in their own worktree. It may start as soon as the wave is named.
2. P-data + P-expose: one agent.
3. P-close.

### Inputs per wave

| Wave | Pack sets (`pack: true`) | Craft only | Fix first (sourced, else Open) | Deck-rule cards to add to the deck builder | Wave cards lifted on opening (recon) | Wave questions |
|---|---|---|---|---|---|---|
| W2 | EXPERT1 (X6), GVG, TGT, BOOMSDAY, TROLL, DALARAN | LOE, LEGACY | EX1_158 (Treant in the dead minion's slot), EX1_625 (third cast: 3 damage; its pin `PoweredUpGlowTests.LegacyCore` is a re-record question) | BOT_914 Whizbang the Wonderful (deck replaced by a recipe), DAL_800 Zayle (1-card deck) | EXPERT1 2, GVG 10, TGT 3, BOOMSDAY 1, TROLL 2, DALARAN 2, LOE 3, LEGACY 79 | X6 EXPERT1's pack: today's `LEGACY` pack type (old economy, 169-card pool, booster 1) or a fair pack over EXPERT1 on booster 1 |
| W3 | ULDUM, DRAGONS | YEAR_OF_THE_DRAGON | - | - | 48, 136, 34 | - |
| W4 | BLACK_TEMPLE, SCHOLOMANCE, DARKMOON_FAIRE | DEMON_HUNTER_INITIATE | DMF_519, YOP_026, SCH_270 (retail unproven: owner) | - | 135, 134, 170, 20 | The Demon Hunter class in Wild decks |
| W5 | THE_BARRENS, STORMWIND, ALTERAC_VALLEY | - | BAR_032 (owner) | - | 170, 170, 169 | - |
| W6 | THE_SUNKEN_CITY, REVENDRETH, RETURN_OF_THE_LICH_KING | PATH_OF_ARTHAS | RLK_821 (Beast only) | Prince Renathal (40 cards) | 156, 170, 181, 26 | Death Knight runes in Wild |
| W7 | BATTLE_OF_THE_BANDS, TITANS, WILD_WEST | - | ETC_379, JAM_002, TTN_835 (owner) | E.T.C. (sideboard) | 182, 182, 182 | - |
| W8 | WHIZBANGS_WORKSHOP, WONDERS (pack: owner question), ISLAND_VACATION, SPACE | - | - | Zilliax (modules), Splendiferous Whizbang, Tourist | 183, 147, 183, 194 | Whether WONDERS had a retail pack |

The wave sizes from W3 on are this plan's sizing ("left to the builder"). The release order follows the recon table.

### Procedure

- [ ] **P1 Fix first** (chunk P-fix, like W1.1).
  - Write a card scenario in `tests/cards` that fails, then the fix in the card's engine file.
  - Run `cards`, `goldens`, `engine-proof`, `fuzz` and `ai-golden`.
  - Moved verify lines go on the wave's list (X2-style). Unsourced behaviour goes to Open, and its set stays closed.
  - Commit `fix(cards): ...`.
- [ ] **P2 Deck rules** (only if the wave has deck-rule cards).
  - Add each rule to the one Wild deck-validation path: `LocalShop.ValidateDeck(..., format: "Wild")`, which the
    exposure harness also uses.
  - Each rule gets a `tests/shop/WildDeckRulesTests.cs` test with the card's sourced rule. Examples: Tourist, one per
    deck and a card of the Tourist's class allowed; Renathal, a deck of 40 and 35 Health.
  - The client deck builder's size and limit hooks (`NativeDeckLimits.cs`) follow the same rule.
  - A rule with no source is Open.
- [ ] **P3 Data and exclusions** (like W1.2): research and source each pack set's exclusions; set `pack` per D2 and the
  wave table; craft-only rows keep `pack: false`.
- [ ] **P4 Exposure** (like W1.3): `bp.sh wildset` per set, twice and the same; `wildcard` for unplayed cards; triage.
  - The wave's sets with many wave cards (ULDUM onward) run with `GAMES=6`.
  - A set over 180 cards is split with `FROM`/`N` card ranges. The harness reads `FROM` and `N` as card-index ranges
    over the ordinal card list.
- [ ] **P5 Open** (like W1.4): `opened: true` + `packPoolSha256` per passing set, with its summary line.
  - Lifting is automatic, because a set's `AddedCards` cards become Wild-legal only when it is opened. Check:
    - `ClosedSetNotOwnable`/`OpenedSetOwnable` with the wave's sets;
    - the adventure checks of the Global Constraints (`DungeonRunBuild`, `DungeonRunValidator`, `DungeonRunAdmission`,
      `Cards.cs:141-153` unchanged), run with `verify/bin/same.sh` on `adv/*` and the `p9` suites.
- [ ] **P6 Close-out** (like W1.5): one full run, one review, one fix batch, a HANDOFF §3.13 entry for the wave, and a
  live-test package. The live test is W1's list with the wave's sets, plus a real drag of each deck-rule card and of one
  hero card per wave if the wave has any. The next wave does not wait for the owner's live check (C3); a failed live
  check closes the set again (`opened: false` + a new pack-rule decision if the pool must change).

---

## Open

Nothing here is filled by a guess. The plan says where each item blocks.

### Owner answers (2026-12-07, binding)

- O1: keep the committed Standard booster ids (no Standard change).
- W0-2: a rank tier's reward is paid once across Standard and Wild (confirm retail's rule with a source in W0-E; if a
  source says otherwise, report it).
- W1-3: hero cards of opened sets become craftable (Legendary craft cost).
- W1-5: fix every "from another class" check on the shared helper now (chunk W1-F, with W1.1).
- X2 (for the UNG_061 / LOOT_051 / W1-5 fixes only): re-record the verify and bosspilot lines those fixes move; list each
  line and its cause in the W1-F report and the close-out.
- X6: EXPERT1 opens in W2 as a fair pack on booster 1.
- Start: approved (W0 and W1).

### Owner questions

| Id | Question | Blocks |
|---|---|---|
| O1 | (Spec) The booster ids already committed for the Standard sets (`eligibility-v1.json` `boosters`, from the client enum): keep them, or move them to runtime resolution too? | Nothing in W0-W1; this plan leaves them untouched |
| O2 follow-up | If the W0 log says `no set link` (the client's booster record has no card-set property), how should a set be linked to its booster? | Every Wild pack (the sets stay craft only, as O2 says) |
| W0-1 | C2: retail's Wild copy limit across CORE / LEGACY / EXPERT1 printings of one card. Asked only if Task W0.8 step 1 finds no source. | Opening any set |
| W0-2 | Wild rank tier rewards: does reaching a tier in Wild pay that tier's reward again, or once across both formats? | Wild tier rewards (held until answered) |
| W1-1 | Each W1 exclusion candidate the research cannot source (filled in by Task W1.2) | That card's place in its pack pool |
| W1-2 | Are the six GILNEAS Hall of Fame cards (GIL_130, GIL_530, GIL_692, GIL_826, GIL_837, GIL_838) in Witchwood packs? | GILNEAS pool pin (the set opens with them out; a change later needs a new pack-rule version, so answer before W1.4) |
| W1-3 | Hero cards (GIL_504; ICC_481, ICC_827-834) are not craftable today (`LocalCrafting.GetIneligibility` HeroOrNonCard). Retail crafts them; allow it for opened sets? | Crafting those 10 cards (they still come from packs) |
| W1-4 | UNG_061 with a multi-class card (GANGS Kabal / Goons / Lotus, whose `Class` is NEUTRAL with a multi-class group; dual-class cards): does it count as "from another class" for a hero of none of its classes, and for one of its classes? | Only those plays; UNG_061 counts them as Neutral (not counted) until answered |
| W1-5 | Other "from another class" checks count Neutral cards: GIL_672 Spectral Cutlass (`GilneasCardsGen.cs:1302`, a W1 card), DAL_714 and its siblings via `SelfCondition.HoldingAnotherClassCard` (`SelfCondition.cs:178`), and the generation-pool copies in `Wave4M*`/`Wave5*`/`Wave6*` that omit `INVALID`. Fix them on the helper now (moves adventure lines where these cards appear) or leave them? | Nothing; GILNEAS opens with GIL_672 as it is today |
| X6 | (W2) EXPERT1's pack: today's `LEGACY` type or a fair pack over EXPERT1 on booster 1? | W2's EXPERT1 pack |
| Wn | Each later wave's unsourced items, from the wave table (DMF_519, YOP_026, SCH_270, BAR_032, ETC_379, JAM_002, TTN_835, WONDERS' pack) | Their sets |

### Re-records (owner's yes needed)

| Id | What | When |
|---|---|---|
| X1 | Pinned counts or hashes that move in engine-proof Wild-policy proofs at W0 (Task W0.1 step 7), and at each opening (W1.4) | Listed at W0.9 and W1.5 |
| X2 | Verify and bosspilot lines moved by the UNG_061 and LOOT_051 fixes (adventure decks hold both) and by each later wave's fixes; EX1_625's pin `PoweredUpGlowTests.LegacyCore` (W2) | Listed at W0.9 and in each wave's close-out |
| X3 | An engine bug the exposure harness finds in an always-Wild set (HOF) during W0.8 | Reported at once |
| X4 | Recording a run-stage baseline for the exposure harness: it is built only, like the other fair-AI harnesses; its records are `bp.sh` results. Asked if the owner wants them under `verify/baseline/bp` | After W1.3 |
| X9 | If `MemberRoundTrip` (Task W0.1) finds fields where engine cards and the client export disagree for Past members, which source wins for Wild-only members | The Wild pool wiring (W0.1 step 5) |

## Concerns

1. **Wild pool at W0 is not empty.** Because C1 makes Classic, Legacy, Hall of Fame and Basic Wild-legal, the Wild
   random pool has those cards from W0 on, before any set opens. This is the spec's rule, but it means W0 already
   changes what Wild games generate (none existed before).
2. **Discover in Wild draws Wild.** Modern cards' Standard-scope generation (`OfflineCardPools`, `PoolScope.Standard`)
   draws from the Wild pool in a Wild game (Task W0.1 step 5). That is retail's behaviour as G1 reads it, but it is the
   largest behaviour change in W0. The exposure runs cover only the set under test, not every modern card in Wild.
3. **C7 names a practice queue SoloStone does not have.** The plan gives Wild Ranked and Casual only. Say if a practice
   mode is wanted.
4. **Resuming a Wild match across an update** that opened another set uses the new pool for the rest of that match. A
   pin in the snapshot would change the snapshot schema fingerprint, which the plan avoids.
5. **The booster-to-set link cannot be seen from the repository.** If the client's booster record has no card-set
   property, W0 still works but sells no Wild pack until O2's follow-up is answered.
6. **Native collection size.** Opening sets widens `CraftableCardIds`, and the native collection registers a Normal and
   a Golden entry per craftable card. W1 adds about 1,000 cards. Watch the collection's load time in the W1 live test.
7. **Downgrades.** A save with Wild packs, a Wild ladder or a `"Wild"` deck does not load in a build from before W0
   (HANDOFF note in W0.9).
8. **The exposure rule "every card played once"** proves the card resolves in real games. It does not prove retail
   behaviour; the card's own wave proofs (`CardsWave<N>Proof`) are the evidence for that, and W2+ sets with many
   "retail unproven" cards keep those items as Open.
